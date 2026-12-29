using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security;
using System.ServiceProcess;
using Microsoft.Win32;

namespace DotNet.NemesIIS.Hot.Fix.Core
{
    /// <summary>基于真实注册表的 OS 读取器。</summary>
    public sealed class WindowsOsRegistryReader : IOsRegistryReader
    {
        private const string CurrentVersion = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion";

        public string GetString(string keyPath, string valueName)
        {
            try
            {
                using (var key = Registry.LocalMachine.OpenSubKey(NormalizePath(keyPath)))
                {
                    if (key == null) return null;
                    object v = key.GetValue(valueName);
                    return v == null ? null : Convert.ToString(v);
                }
            }
            catch (SecurityException) { return null; }
            catch (UnauthorizedAccessException) { return null; }
        }

        public int GetInt(string keyPath, string valueName)
        {
            string raw = GetString(keyPath, valueName);
            int result;
            if (int.TryParse(raw, out result)) return result;
            return 0;
        }

        /// <summary>去掉 HKEY_LOCAL_MACHINE\ 前缀，OpenSubKey 只接受子键路径。</summary>
        private static string NormalizePath(string keyPath)
        {
            if (string.IsNullOrEmpty(keyPath)) return keyPath;
            string p = keyPath.TrimStart('\\');
            string[] prefixes = { @"HKEY_LOCAL_MACHINE\", @"HKLM\", @"HKEY_LOCAL_MACHINE/", @"HKLM/" };
            foreach (string prefix in prefixes)
            {
                if (p.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    return p.Substring(prefix.Length);
            }
            return p;
        }
    }

    /// <summary>基于真实注册表的 .NET Framework 读取器，显式区分 32/64 位视图。</summary>
    public sealed class WindowsNetFxRegistryReader : INetFxRegistryReader
    {
        private static RegistryView ToView(RegistryViewLite view)
        {
            switch (view)
            {
                case RegistryViewLite.Registry32: return RegistryView.Registry32;
                case RegistryViewLite.Registry64: return RegistryView.Registry64;
                default: return RegistryView.Default;
            }
        }

        public int? GetDword(string keyPath, string valueName, RegistryViewLite view)
        {
            try
            {
                using (var baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, ToView(view)))
                using (var key = baseKey.OpenSubKey(keyPath))
                {
                    if (key == null) return null;
                    object v = key.GetValue(valueName, null);
                    if (v == null) return null;
                    if (v is int) return (int)v;
                    int parsed;
                    if (int.TryParse(v.ToString(), out parsed)) return parsed;
                    return null;
                }
            }
            catch (Exception) { return null; }
        }

        public string GetString(string keyPath, string valueName, RegistryViewLite view)
        {
            try
            {
                using (var baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, ToView(view)))
                using (var sub = baseKey.OpenSubKey(keyPath))
                {
                    if (sub == null) return null;
                    object v = sub.GetValue(valueName, null);
                    return v == null ? null : v.ToString();
                }
            }
            catch (Exception) { return null; }
        }

        public bool KeyExists(string keyPath, RegistryViewLite view)
        {
            try
            {
                using (var baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, ToView(view)))
                using (var key = baseKey.OpenSubKey(keyPath))
                {
                    return key != null;
                }
            }
            catch (Exception) { return false; }
        }
    }

    /// <summary>基于真实文件系统的文件版本读取器。</summary>
    public sealed class WindowsFileInspector : IFileInspector
    {
        public bool FileExists(string path)
        {
            try { return File.Exists(path); }
            catch (Exception) { return false; }
        }

        public string GetFileVersion(string path)
        {
            try
            {
                if (!File.Exists(path)) return null;
                FileVersionInfo fvi = FileVersionInfo.GetVersionInfo(path);
                return fvi.FileVersion;
            }
            catch (Exception) { return null; }
        }

        public DateTime? GetLastWriteTimeUtc(string path)
        {
            try
            {
                if (!File.Exists(path)) return null;
                return File.GetLastWriteTimeUtc(path);
            }
            catch (Exception) { return null; }
        }
    }

    /// <summary>基于真实系统的 IIS / ASP.NET 状态读取器。</summary>
    public sealed class WindowsIisInspector : IIisInspector
    {
        public bool IsIisInstalled()
        {
            try
            {
                using (var sc = new ServiceController("W3SVC"))
                {
                    // W3SVC 服务存在即视为安装了 IIS（无论是否运行）；
                    // 服务不存在时访问 Status 会抛异常 → 走注册表 InetSrv 兜底判断。
                    // （discard 写法仅为触发服务存在性检查，避免 CS0219 未用变量警告。）
                    _ = sc.Status;
                    return true;
                }
            }
            catch (Exception)
            {
                // 服务不存在时通过注册表 InetSrv 兜底判断
                try
                {
                    using (var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\InetSrv"))
                        return key != null;
                }
                catch (Exception) { return false; }
            }
        }

        /// <summary>
        /// ASP.NET 是否注册进 IIS（B6 双口径）：
        ///  1) 注册表 ASP.NET 键存在 → 机器上装过 ASP.NET（必要条件）；
        ///  2) applicationHost.config 中存在 ASP.NET 处理程序映射 → 真正挂载进 IIS（充分条件）。
        /// 原实现只查注册表键，把"装过 ASP.NET"误报为"已注册"，暴露面判定偏激进。
        /// 配置读取失败时退回注册表口径（fail-open，避免环境异常导致误报"未注册"）。
        /// </summary>
        public bool IsAspNetRegistered()
        {
            if (!AspNetRegistryKeyExists()) return false;
            bool? mapped = IsAspNetMappedInConfigFile(HostConfigPath());
            return mapped ?? true;
        }

        private static string HostConfigPath()
        {
            string winDir = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            return Path.Combine(winDir, "system32", "inetsrv", "config", "applicationHost.config");
        }

        private static bool AspNetRegistryKeyExists()
        {
            try
            {
                using (var key = Registry.LocalMachine.OpenSubKey(
                    @"SOFTWARE\Microsoft\ASP.NET"))
                {
                    if (key != null) return true;
                }
                using (var key = Registry.LocalMachine.OpenSubKey(
                    @"SOFTWARE\WOW6432Node\Microsoft\ASP.NET"))
                {
                    return key != null;
                }
            }
            catch (Exception) { return false; }
        }

        private static string GetAttr(System.Xml.XmlNode node, string name)
        {
            var a = node.Attributes != null ? node.Attributes[name] : null;
            return a == null ? null : a.Value;
        }

        /// <summary>
        /// 检查 IIS applicationHost.config 是否包含 ASP.NET 处理程序映射。
        /// 返回 true=已挂载；false=配置可读但无映射；null=配置缺失/读取失败（无法判定）。
        /// 零第三方依赖的局部启发式：handlers/modules 等集合的 add 元素中，
        /// type 以 System.Web 开头、或 name 含 "aspnet"、或 image 含 "aspnet_isapi" 即视为已挂载。
        /// </summary>
        internal static bool? IsAspNetMappedInConfigFile(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return null;
            try
            {
                var doc = new System.Xml.XmlDocument();
                doc.Load(path);
                foreach (System.Xml.XmlNode node in doc.GetElementsByTagName("add"))
                {
                    string type = GetAttr(node, "type");
                    string name = GetAttr(node, "name");
                    string image = GetAttr(node, "image");
                    if ((type != null && type.StartsWith("System.Web", StringComparison.OrdinalIgnoreCase)) ||
                        (name != null && name.IndexOf("aspnet", StringComparison.OrdinalIgnoreCase) >= 0) ||
                        (image != null && image.IndexOf("aspnet_isapi", StringComparison.OrdinalIgnoreCase) >= 0))
                        return true;
                }
                return false;
            }
            catch (Exception) { return null; }
        }

        public string GetW3SvcStatus()
        {
            try
            {
                using (var sc = new ServiceController("W3SVC"))
                    return sc.Status.ToString();
            }
            catch (Exception) { return L.Get("service.notFound"); }
        }

        public string GetAspNetFeatureState()
        {
            // IIS-ASPNET45 可选功能状态：通过 DISM 查询开销较大，这里以文件存在性近似。
            try
            {
                string winDir = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
                string aspnetFilter = Path.Combine(winDir, "system32", "aspnet_filter.dll");
                return File.Exists(aspnetFilter) ? L.Get("service.enabled") : L.Get("service.disabled");
            }
            catch (Exception) { return L.Get("service.unknown"); }
        }
    }

    /// <summary>
    /// 基于真实系统的运行时重启状态读取器（识别"补丁已装但未重启整机"）。
    /// 微软明确：.NET Framework 安全更新安装后必须重启整机，仅回收应用池/重启 IIS 不足以卸载内存中旧的 System.Web.dll。
    /// 提供三类证据：① 本次开机时间（GetTickCount64）；② CBS / WindowsUpdate 待重启标志；
    /// ③ 仍在运行的 w3wp.exe 启动时间。
    /// 注意：系统级待重启标志可能由其它更新/驱动留下且长期不清除，不能单独作为"本补丁未生效"的证据。
    /// </summary>
    public sealed class WindowsRuntimeRestartInspector : IRuntimeRestartInspector
    {
        private const string CbsKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Component Based Servicing";
        private const string WuKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\WindowsUpdate\Auto Update";
        private const string SessionKey = @"SYSTEM\CurrentControlSet\Control\Session Manager";

        [DllImport("kernel32.dll")]
        private static extern ulong GetTickCount64();

        /// <summary>本次开机的 UTC 时间；调用 GetTickCount64 后立刻取 UtcNow，误差仅微秒级。</summary>
        public DateTime? GetBootTimeUtc()
        {
            try
            {
                ulong ms = GetTickCount64();
                if (ms == 0 || ms > (ulong)TimeSpan.MaxValue.TotalMilliseconds) return null;
                DateTime now = DateTime.UtcNow;
                return now - TimeSpan.FromMilliseconds((double)ms);
            }
            catch (Exception) { return null; }
        }

        public bool IsRebootPending()
        {
            try
            {
                using (var key = Registry.LocalMachine.OpenSubKey(CbsKey))
                if (key != null && key.OpenSubKey("RebootPending") != null) return true;
            }
            catch (Exception) { }
            try
            {
                using (var key = Registry.LocalMachine.OpenSubKey(WuKey))
                if (key != null && key.OpenSubKey("RebootRequired") != null) return true;
            }
            catch (Exception) { }
            try
            {
                using (var key = Registry.LocalMachine.OpenSubKey(SessionKey))
                {
                    object v = key == null ? null : key.GetValue("PendingFileRenameOperations", null);
                    string[] ops = v as string[];
                    if (ops != null && ops.Length > 0) return true;
                }
            }
            catch (Exception) { }
            return false;
        }

        public DateTime? GetOldestW3wpStartTimeUtc()
        {
            DateTime? oldest = null;
            try
            {
                foreach (var p in Process.GetProcessesByName("w3wp"))
                {
                    using (p)
                    {
                        try
                        {
                            DateTime start = p.StartTime.ToUniversalTime();
                            if (!oldest.HasValue || start < oldest.Value) oldest = start;
                        }
                        catch (Exception)
                        {
                            // 无权读取个别进程的 StartTime 时跳过，不影响其余进程判断
                        }
                    }
                }
            }
            catch (Exception) { }
            return oldest;
        }
    }
}
