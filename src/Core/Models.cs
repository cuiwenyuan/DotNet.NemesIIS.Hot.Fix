using System;
using System.Collections.Generic;

namespace DotNet.NemesIIS.Hot.Fix.Core
{
    /// <summary>漏洞风险判定结果。</summary>
    public enum RiskLevel
    {
        /// <summary>未检测到该 .NET 分支，不适用。</summary>
        NotInstalled,
        /// <summary>版本达到或超过修复基线，安全。</summary>
        Safe,
        /// <summary>版本低于修复基线，受漏洞影响。</summary>
        Vulnerable,
        /// <summary>磁盘文件版本已达标，但存在待重启标志或 IIS 工作进程仍加载旧版 DLL，需重启整机后生效。</summary>
        RestartRequired,
        /// <summary>无法可靠判定（版本读取失败或格式异常）。</summary>
        Unknown
    }

    /// <summary>.NET Framework 主分支。3.5 与 4.x 是两条独立的可共存产品线。</summary>
    public enum FrameworkBranch
    {
        Net35,
        Net462,
        Net47,
        Net471,
        Net472,
        Net48,
        Net481
    }

    /// <summary>操作系统画像，用于匹配 3.5/4.8.1 的不同阈值与 KB。</summary>
    public enum OsProfile
    {
        Unknown,
        Win10_1607_Server2016,
        Win10_1809_Server2019,
        Win10_21H2,
        Win10_22H2,
        Win11_21H2,
        Win11_22H2,
        Win11_23H2,
        Win11_24H2_25H2_Server2025,
        Win11_26H1,
        Win11_26H2,
        Server2022,
        /// <summary>已停止支持的旧版 Windows（Server 2008/2012 系列、Win10 1507~1803 等），官方不再提供本次更新。</summary>
        LegacyUnsupported
    }

    /// <summary>OS 画像分析结果，含不确定性标志。不确定性用于触发保守阈值与人工核对提示。</summary>
    public sealed class OsProfileAnalysis
    {
        public OsProfile Profile { get; set; }
        public string Reason { get; set; }
        /// <summary>true 表示缺少 DisplayVersion 等关键信息、只能按构建号推测，需人工核对。</summary>
        public bool Uncertain { get; set; }
    }

    /// <summary>补丁包类型。</summary>
    public enum PackageKind
    {
        Ms,      // .msu 独立更新
        Runtime  // NDPxx x64/allos 运行时安装程序 .exe
    }

    /// <summary>操作系统识别结果。</summary>
    public sealed class OsInfo
    {
        public string ProductName { get; set; }
        public string DisplayVersion { get; set; }
        public int CurrentBuild { get; set; }
        public int Ubr { get; set; }
        public bool Is64Bit { get; set; }
        public OsProfile Profile { get; set; }
        public string ProfileReason { get; set; }
        /// <summary>画像是否不确定（缺 DisplayVersion 等），为真时应按保守阈值并提示人工核对。</summary>
        public bool IsProfileUncertain { get; set; }

        /// <summary>
        /// 与检测画像一致的展示名称。
        /// 关键：Windows 11 注册表 ProductName 至今仍写 "Windows 10 Pro"（微软历史遗留），
        /// 直接用它展示会与 Profile=Win11_* 自相矛盾。此处以 Profile 为准输出正确的产品代数，
        /// 仅从 ProductName 抽取版本类型后缀（Pro / Home / Enterprise …）。
        /// </summary>
        public string DisplayName
        {
            get
            {
                string p = (ProductName ?? string.Empty).Trim();
                // 服务器与旧版/未知系统：注册表 ProductName 本身准确，原样展示，
                // 避免把 "Windows Server 2022 Standard" 错拼成 "Windows 11 …"。
                if (p.IndexOf("server", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    Profile == OsProfile.LegacyUnsupported || Profile == OsProfile.Unknown)
                    return p;

                string family = OsDetector.DisplayFamily(Profile);
                string edition = EditionOf(p);
                return string.IsNullOrEmpty(edition) ? family : family + " " + edition;
            }
        }

        /// <summary>从注册表 ProductName 抽取版本类型后缀（Pro / Home China / Enterprise …）。</summary>
        private static string EditionOf(string productName)
        {
            string p = (productName ?? string.Empty).Trim();
            if (p.Length == 0) return string.Empty;
            int i = p.IndexOf("Windows ", StringComparison.OrdinalIgnoreCase);
            if (i < 0) return string.Empty;
            string tail = p.Substring(i + "Windows ".Length).Trim();
            // 跳过代数段：如 "10 Pro" / "11 Home China" → 取 "Pro" / "Home China"。
            int sp = tail.IndexOf(' ');
            if (sp < 0) return string.Empty;
            return tail.Substring(sp + 1).Trim();
        }

        public override string ToString()
        {
            return string.Format("{0} ({1}) build {2}.{3} [{4}]",
                DisplayName, DisplayVersion, CurrentBuild, Ubr, Profile);
        }
    }

    /// <summary>单个 .NET Framework 分支的检测结果（证据 + 判定）。</summary>
    public sealed class FrameworkInfo
    {
        public FrameworkBranch Branch { get; set; }
        public string DisplayName { get; set; }
        /// <summary>注册表 Release DWORD（4.x）；3.5 为 0。</summary>
        public int Release { get; set; }
        /// <summary>注册表 Version 字符串（仅作展示，不作为判定依据）。</summary>
        public string RegistryVersion { get; set; }
        /// <summary>System.Web.dll 或 mscorwks.dll 的文件版本（判定依据）。</summary>
        public string FileVersion { get; set; }
        /// <summary>用于取文件版本的实际路径。</summary>
        public string FilePath { get; set; }
        /// <summary>该文件版本是否读取成功。</summary>
        public bool FileVersionReadOk { get; set; }
        /// <summary>最后一次写文件的 UTC 时间（辅助佐证）。</summary>
        public DateTime? FileLastWriteUtc { get; set; }

        public RiskLevel Risk { get; set; }
        /// <summary>磁盘版本已达标但补丁尚未在内存中生效（仅 RiskLevel.RestartRequired 时为 true）。</summary>
        public bool RestartPending { get; set; }
        /// <summary>触发"需重启"的具体证据说明（仅 RiskLevel.RestartRequired 时非空）。</summary>
        public string RestartEvidence { get; set; }
        /// <summary>系统存在通用待重启标志，但补丁文件写入早于本次开机，故未据此判定"需重启"。</summary>
        public bool GenericRebootPending { get; set; }
        /// <summary>本分支在该 OS 上应达到的修复基线版本。</summary>
        public string RequiredVersion { get; set; }
        public string RiskReason { get; set; }

        public override string ToString()
        {
            return string.Format("{0}: file={1} required={2} => {3}",
                DisplayName, FileVersion, RequiredVersion, Risk);
        }
    }

    /// <summary>IIS / ASP.NET 运行时状态。</summary>
    public sealed class IisInfo
    {
        public bool IisInstalled { get; set; }
        public bool AspNetRegistered { get; set; }
        public string W3SvcStatus { get; set; }
        public string AspNetFeatureState { get; set; }
        public string Detail { get; set; }
    }

    /// <summary>完整检测快照。</summary>
    public sealed class ScanSnapshot
    {
        public DateTime ScannedAtUtc { get; set; }
        public string MachineName { get; set; }
        public OsInfo Os { get; set; }
        public IisInfo Iis { get; set; }
        public List<FrameworkInfo> Frameworks { get; set; }

        public bool HasVulnerability
        {
            get
            {
                if (Frameworks == null) return false;
                foreach (var f in Frameworks)
                {
                    if (f.Risk == RiskLevel.Vulnerable) return true;
                }
                return false;
            }
        }

        /// <summary>是否存在"补丁已装但需重启整机"的分支（与 HasVulnerability 区分，避免误导出重装方案）。</summary>
        public bool HasRestartPending
        {
            get
            {
                if (Frameworks == null) return false;
                foreach (var f in Frameworks)
                {
                    if (f.Risk == RiskLevel.RestartRequired) return true;
                }
                return false;
            }
        }

        /// <summary>是否存在"系统有通用待重启标志，但补丁早于本次开机且已生效"的分支（用于解释说明，非告警）。</summary>
        public bool HasGenericRebootPending
        {
            get
            {
                if (Frameworks == null) return false;
                foreach (var f in Frameworks)
                {
                    if (f.GenericRebootPending) return true;
                }
                return false;
            }
        }

        public ScanSnapshot()
        {
            Frameworks = new List<FrameworkInfo>();
        }
    }

    /// <summary>针对某一受影响分支的修复方案（下载/安装所需全部信息）。</summary>
    public sealed class PatchPlan
    {
        public FrameworkBranch Branch { get; set; }
        public string DisplayName { get; set; }
        public string RequiredVersion { get; set; }
        public string CurrentVersion { get; set; }
        public string OsProfileName { get; set; }
        /// <summary>微软安全更新 KB 编号，如 5137282。</summary>
        public string KbNumber { get; set; }
        /// <summary>微软官方发布说明 / KB 支持页地址。</summary>
        public string OfficialPageUrl { get; set; }
        /// <summary>微软更新目录搜索地址（用户可手动下载）。</summary>
        public string CatalogSearchUrl { get; set; }
        /// <summary>建议的更新包文件名（用于离线导入时提示）。</summary>
        public string SuggestedFileName { get; set; }
        public PackageKind PackageKind { get; set; }
        /// <summary>安装后是否需要重启才能生效。</summary>
        public bool RequiresRestart { get; set; }
        /// <summary>补充提示（如 26H2 特殊阈值、3.5 完整产品更新等）。</summary>
        public string Note { get; set; }

        /// <summary>下拉框中显示的可读文本：分支 + KB + 修复基线。</summary>
        public override string ToString()
        {
            string kb = string.IsNullOrEmpty(KbNumber) ? "-" : "KB" + KbNumber;
            return DisplayName + "  (" + kb + "  →  " + RequiredVersion + ")";
        }
    }

    /// <summary>补丁获取结果。</summary>
    public sealed class PackageAcquireResult
    {
        public bool Success { get; set; }
        public string LocalPath { get; set; }
        public string Message { get; set; }
    }

    /// <summary>签名校验结果。</summary>
    public sealed class SignatureResult
    {
        public bool Valid { get; set; }
        public bool SignedByMicrosoft { get; set; }
        public string SignerName { get; set; }
        public string Message { get; set; }
    }

    /// <summary>安装执行结果。</summary>
    public sealed class InstallResult
    {
        public bool Success { get; set; }
        public int ExitCode { get; set; }
        public bool RestartRequired { get; set; }
        public string Message { get; set; }
    }
}
