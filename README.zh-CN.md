# DotNet.NemesIIS.Hot.Fix

> 🌐 Language / 语言: [English](README.md) | **简体中文**

针对 **CVE-2026-142748（NemesIIS）** 的 Windows 免安装检测与修复工具（服务器与客户端均适用）。

- 漏洞：IIS + 经典 ASP.NET（.NET Framework）运行时编译管线代码注入，CVSS 9.8，未认证远程代码执行。
- 影响：.NET Framework 3.5 / 4.6.2 / 4.7 / 4.7.1 / 4.7.2 / 4.8 / 4.8.1。
- **不在影响范围**：.NET Framework 4.5 / 4.5.1 / 4.5.2、4.6 / 4.6.1、ASP.NET Core、.NET 5+。详见下方「不在补丁范围 / 不受影响的情形」。
- 形态：单个 `DotNet.NemesIIS.Hot.Fix.exe`，WinForms 界面，免安装，双击即用。
- 依赖：**零第三方 NuGet**（含 `Wangcaisoft.DotNet.Util` 也未使用）；仅 .NET Framework BCL + Win32 P/Invoke。

## ★ 三条处理原则（务必先读）

实施修复前，请按以下顺序遵循这三条原则：

1. **能用 Windows Update 更新的优先使用，并且更新到最新——也就是把所有补丁都打上。** 只要 Windows Update / WSUS 能提供更新，就用方式 ① 一键安装，并把系统更新到最新状态。打齐补丁可一次性清除本漏洞及其它已知风险；手动下载仅作为 WUA 找不到更新时的兜底手段。
2. **IIS 中已安装、但现在不再使用的 .NET 2.0 / 3.5，请从 IIS 中移除，而不是给它打补丁。** 移除不再使用的老组件可以彻底消除攻击面。操作步骤见：[从 IIS 移除不再使用的 .NET Framework 2.0 / 3.5](docs/remove-dotnet35-from-iis.zh-CN.md)。移除前请先确认没有任何程序依赖它。
3. **对于微软官方已不再提供 Windows Update 安全更新支持的操作系统，官方口径下唯一根治办法就是升级 OS。** Windows 11 21H2/22H2/23H2、Server 2008/2012 等已停止支持的版本，官方矩阵中没有对应补丁。工具不会给出错误 KB；如果短期无法迁移，可评估第三方过渡方案（**0patch 微补丁**，付费且非官方、不要求 ESU；叠加载体 ACL DENY / 请求过滤 / RASP-WAF 缓解），详见[已停服 OS 的过渡方案](docs/legacy-os-options.zh-CN.md)。升级到受支持的操作系统仍是根治。

> 这三条原则同样显示在工具的「说明」页和「修复方案」页，确保在决策时一目了然。

**补充：web.config 临时缓解。** 当机器暂时无法打补丁、或运行的是已停止支持的 OS 时，运行在 **CLR 4.0** 应用池中的 ASP.NET 应用可在 `web.config` 中设置 `<httpRuntime targetFramework="4.6.2" />`（或更高，但不超过已装版本）来关闭旧版路径处理，从而降低暴露面。这**只是临时缓解，绝不能替代补丁**；**对 .NET 3.5 / CLR 2.0 完全无效**；且必须先灰度测试。完整步骤见：[用 Web.Config 临时缓解 NemesIIS](docs/web-config-mitigation.zh-CN.md)。在已停服 OS 上点击"一键修复"时，工具会**按分支列出对应的临时缓解措施**（3.5 给 `urlLinePragmas` 与移除指引；4.x 给 `targetFramework` 开关），并询问是否打开缓解指南——无官方补丁不等于无路可走（Issue #1）。针对老 OS 的 0patch 与载体 ACL DENY 等更多选项见[已停服 OS 的过渡方案](docs/legacy-os-options.zh-CN.md)。

## 正确的检测口径（本工具的核心）

判定是否已修复**必须看文件版本**，而不是注册表的 `Version` 字符串（后者是运行时版本，会误判——实测有机器注册表显示 `4.8.10008`，文件版本却是 `4.8.10011.0`）。

| 分支 | 判定依据文件 | 修复基线 |
|---|---|---|
| 4.8.1 | `%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\System.Web.dll` | 4.8.9366.0（**仅 Win11 26H2 为 4.8.10011.0**） |
| 4.8 | 同上 | 4.8.4813.0 |
| 4.6.2~4.7.2 | 同上 | 4.7.4152.0 |
| 3.5 | `%WINDIR%\Microsoft.NET\Framework64\v2.0.50727\mscorwks.dll` | 2.0.50727.9192（1809/2019 为 .9077；1607/2016 为 .8990） |

注册表 `Release` 仅用于判定**大版本分支**（4.6.2/4.7/4.7.2/4.8/4.8.1），不用于判定是否已打补丁。`FileVersion` 常见的 `built by: xxxx` 后缀会被自动剥离后再做数值比较。

## OS 覆盖范围（对照微软 2026-12-08 官方矩阵）

工具按 `DisplayVersion`（营销版本标签，优先）+ `CurrentBuild`（构建号，兜底）识别 OS，客户端与服务器均覆盖。官方矩阵内的版本全部支持：

| 官方覆盖的 OS | 画像 | 4.8.1 基线 | KB |
|---|---|---|---|
| Windows 11 26H2 | Win11_26H2 | 4.8.10011.0 | 5137299 |
| Windows 11 26H1 | Win11_26H1 | 4.8.9366.0 | 5137297 |
| Windows 11 24H2 / 25H2 / Server 2025 | 合并画像 | 4.8.9366.0 | 5137282 |
| Windows Server 2022 | Server2022 | 4.8.9366.0 | 5137284 / 5137287 |
| Windows 10 21H2 / 22H2 | 各自画像 | 4.8.9366.0 | 5137285 / 5137288 |
| Windows 10 1809 / Server 2019 | 合并画像 | —（4.8→5137289） | 5137290 |
| Windows 10 1607 / Server 2016 | 合并画像 | —（4.8→5137295） | 5134786 |

> ⚠️ **不在补丁范围的情形（用户必读）**：见下方专章。工具对下列情况**不会给出补丁方案或错误 KB**，请按提示处理。

**防漏报设计**（覆盖审计修复）：
- `DisplayVersion` 缺失时，构建号 ≥26300（含 26H1 的 28000+ 段）一律按**最严格的 26H2 基线**判定，并标记"画像不确定"，宁可误报也不漏报；
- Windows Server 不受 `DisplayVersion` 覆盖（避免 Server 2025 被 "24H2" 标签误导）；
- 22H2/21H2 这类客户端同名标签用构建号区分 Win10/Win11。

> 说明：Windows 11 26H2 的构建号（实测 26300）低于官方对 26H1 所述"28000+"——版本标签与构建号并不严格单调，这正是必须以 `DisplayVersion` 优先、并对模糊构建号保守处理的原因。

## ⚠️ 不在补丁范围 / 不受影响的情形（用户必读）

工具**只对官方受影响清单内的环境给出补丁方案**。以下情形不属于本漏洞的修复范围，工具会明确告知，**不会给出其它 OS 的错误 KB 或假装"已修复"**。

### 一、不受本漏洞影响的 .NET 版本

经多家权威来源交叉核实（锐捷安全天幕实验室、InfoSec Monkey、Decryption Digest、MSRC），受影响清单为 **3.5** 与 **4.6.2～4.8.1**。以下版本**不在受影响范围**：

| .NET 版本 | 是否受影响 | 工具如何处理 |
|---|---|---|
| **4.5 / 4.5.1 / 4.5.2** | ❌ 不受影响 | 不作为受影响分支报告 |
| **4.6 / 4.6.1** | ❌ 不受影响 | 同上（漏洞从 4.6.2 起） |
| ASP.NET Core / .NET 5 / 6 / 7 / 8 / 9+ | ❌ 不受影响 | 不适用（本漏洞只存在于经典 ASP.NET / .NET Framework 的运行时编译管线） |

**关于 .NET Framework 4.5 的明确回答**：

- **4.5 系列不受 CVE-2026-142748 影响。** 官方与各家分析给出的受影响范围都是"3.5 和 4.6.2 起"，中间没有 4.5/4.5.1/4.5.2。代码里也按此口径处理：`ResolveBranchFromRelease` 对低于 4.6.2 的 `Release` 值返回 `null`，即不纳入受影响分支。
- **但"不受此漏洞影响"绝不等于"安全"**：4.5 / 4.5.1 已于 2016-01-12 终止支持，4.5.2 于 2022-04-26 终止支持，**微软不再为它们提供任何安全更新**。如果服务器仍运行 4.5 系列，虽然无需针对本 CVE 打补丁，但仍应尽快迁移到 4.8 / 4.8.1。
- 需要提醒的是：正常安装的 .NET Framework 会**就地升级**——装了 4.8 之后注册表 `Release` 会反映 4.8，而不是停留在 4.5。所以若检测显示的是 4.5，通常是较老的环境或未升级的机器，请结合实际核对。

### 二、受影响但官方本次更新不提供补丁的操作系统（已停止支持）

这些 OS 本身在漏洞影响范围内，但微软 2026-12-08 更新**没有为它们发布补丁**，因此**无补丁可装**：

| 操作系统 | 状态 | 工具如何处理 |
|---|---|---|
| Windows 11 21H2 / 22H2 / 23H2 | 已停止支持，官方矩阵无对应更新 | 提示"已停止支持、无对应补丁"，修复入口拦截，不给错误 KB |
| Windows Server 2008 / 2008 R2 / 2012 / 2012 R2 | 已停止支持（Server 2012/2012 R2 的 ESU 已于 2026-10-13 结束） | 同上；建议升级系统或加装 WAF 等缓解措施 |
| Windows 10 1507 / 1511 / 1703 / 1709 / 1803 等早期版本 | 已停止支持 | 同上（注意：1607 / Server 2016 仍在覆盖范围，见上表） |
| 构建号无法识别 / 画像不明确 | 无法判定 | 按最严格基线保守判定（宁可误报，不漏报），并在报告中标记"画像不确定" |

> 对这类系统，**微软官方口径下唯一根治路径是升级到受支持的操作系统**；边界防护（WAF/IPS 特征库）只能作为临时缓解。若确需过渡，可评估第三方微补丁（0patch，付费、非官方、覆盖 2008 R2 / 2012 / 2012 R2 且不要求 ESU）与 `WinSxS` 载体 ACL DENY 三层缓解，详见[已停服 OS 的过渡方案](docs/legacy-os-options.zh-CN.md)——这些都不是微软官方修复，迁移计划仍应保留。

### 三、其它不在修复范围的情况

- **未安装 IIS 或未启用经典 ASP.NET**：漏洞无 HTTP 暴露面。工具仍会报告框架版本状态，但风险描述会注明暴露面有限；仍建议修复框架组件。
- **ASP.NET Core / .NET 5+ 应用**：不受影响，无需处理。
- **不是单机问题**：Exchange、SharePoint 等使用同一 ASP.NET 代码路径的产品同样受影响，需一并排查（本工具负责框架层判定，具体产品升级另行处理）。

## 常见问题（FAQ）

### Q1：检测报告提示 .NET Framework 3.5（2.0.50727）受影响，但我没跑任何老程序，需要打补丁吗？

通常**不需要打补丁**——很多服务器上的 3.5 是系统默认勾选、或被某个安装程序顺带启用的，业务实际只跑 4.6 及以上。如果确认没有任何程序依赖 .NET 3.5，最干净的做法是**直接关闭/移除这个老组件**，而不是给它打补丁：

- 图形界面：服务器管理器 → 添加角色和功能 → 「功能」页 → 取消勾选 **.NET Framework 3.5 功能** → 完成（客户端：控制面板 → 启用或关闭 Windows 功能）。
- 命令行（管理员）：`dism /online /disable-feature /featurename:NetFx3`（可先用 `dism /online /get-features | findstr NetFx3` 确认准确的功能名）。
- 之后用本工具重新检测，3.5 分支应不再出现；若仍显示，检查注册表 `HKLM\SOFTWARE\Microsoft\NET Framework Setup\NDP\v2.0.50727` 是否有残留。

> ⚠️ 关闭前请确认：依赖 .NET 2.0/3.0/3.5 编写的程序、以及部分老版管理组件将无法启动。不确定时先在测试机验证，或者选择打补丁并保留启用状态。

### Q2：点「一键修复」失败或搜不到更新，怎么办？

一键修复走 Windows Update Agent（WUA），依赖本机的 Windows Update / WSUS 策略。在下列环境容易失败：服务器禁网/只能走代理、WSUS 未审批该 KB、Windows Update 组件异常。此时改用**手动下载安装**，工具已提供入口：

1. 在「修复方案」页选中对应分支，点「打开官方下载页」（或用目录搜索链接）进入微软更新目录，找到该 KB 对应的包；
2. 下载与本机系统/位数匹配的 `.msu`（或 .NET 组件安装程序）；
3. 回到「执行修复」页，切到 **③ 离线导入本地补丁包** 并选中该文件——工具会校验微软签名后静默安装；若服务器能联网且有官方直链，也可改用 **② 在线下载**；
4. 安装后重启，再点「重新检测」复验文件版本是否达到基线。

> 手动下载的 `.msu` 同样带微软签名，工具的 Authenticode 校验会拒绝来源不可信的包。若环境强制走 WSUS，请让管理员先在 WSUS 中审批该 KB，再回到模式 ① 重试。

## 功能

1. **环境检测**：OS 画像、已装 .NET 分支、IIS/ASP.NET 状态，严重度色块展示；额外识别**「补丁已装但需重启整机」**（CBS/WindowsUpdate 待重启标志，或运行中 `w3wp.exe` 启动早于补丁文件写入），不会把未生效的补丁误报为「安全」，也不会导出「重装补丁」方案。
2. **动态方案**：按「OS + .NET 版本」匹配微软 2026-12-08 累积更新 KB（含 26H1/26H2 特例）。
3. **三种修复方式**：
   - ① **Windows Update 一键安装**（推荐）：WUA COM 后期绑定，按 KB 搜索安装，无需手动下载；
   - ② 在线下载补丁包 → 校验微软签名 → 静默安装（粘贴官方直链）；
   - ③ 离线导入本地包 → 校验签名 → 静默安装（适用于禁网服务器）。
4. **权限模型**：检测免提权；仅安装时按需 UAC 提权。
5. **复验报告**：一键重新检测并导出文本报告。
6. **中英双语**：同一个 EXE 内置两套字符串表，界面右下角可随时切换；默认按系统 UI 区域自动选择。也可用命令行强制：`DotNet.NemesIIS.Hot.Fix.exe --lang=en` / `--lang=zh`（大小写不敏感，参数可任意顺序）。切换语言不会丢失日志、扫描结果与当前步骤。`--demo` 参数以内置示例数据启动（模拟主机 WEB-SRV-01 / Windows Server 2022，.NET 4.8 与 3.5 均判定受影响）：加载后自动扫描并禁用全部修复动作，适合截图与文档演示。`--demo-legacy` 使用已停服 OS 示例（Windows Server 2012 R2）预览老 OS 提醒横幅。`--tab=N` 与 `--shot=路径` 为配套演示辅助参数（直落指定页 / 自绘保存整窗位图，见 `.workbuddy/capture-screens.ps1`）；两者仅在与 `--demo` / `--demo-legacy` 同时使用时生效，单独使用会被静默忽略。
7. **关于页**：第 6 个标签页介绍本程序、显示程序集版本，并提供本工具与 Wangcaisoft.DotNet.Util 的 GitHub 仓库、NuGet 包、微软 CVE/公告等可点击链接，另附 **0patch 微补丁官方公告** 与 **已停服 OS 过渡方案文档** 直达链接。窗口图标取自 Wangcaisoft.DotNet.Util 的 NuGet 图标，已嵌入单个 exe。
8. **老 OS 醒目提醒与精确的重启判定**：检测到无官方更新的 Windows（Server 2008/2012 系列、Win11 21H2/22H2/23H2 等）时，环境检测页顶部显示橙色提醒横幅，提供[老 OS 过渡方案](docs/legacy-os-options.zh-CN.md)与 [0patch 微补丁公告](https://support.0patch.com/hc/en-us/articles/41809773803282)一键链接；修复方案页的原则框同样附有这两个链接。「已装补丁·待重启」改为基于明确时间证据判定（补丁文件写入晚于本次开机，或运行中的 `w3wp.exe` 启动早于补丁写入），不再因其它安装器残留的 `PendingFileRenameOperations` 等系统级通用待重启标志误报，而是在报告中说明该标志为何被忽略。

## 界面截图

界面中英双语，下面为中文截图（每张下方附英文版链接）。所有截图均为 `--demo` 演示模式下的运行画面：内置示例数据模拟了一台典型易受攻击主机（**WEB-SRV-01 / Windows Server 2022 21H2**，IIS + ASP.NET 已注册，.NET 4.8 与 3.5 均低于修复基线），非对你主机的真实检测结果。

**步骤 1 — 说明页**

![说明页（中文）](docs/screenshots/01-overview-zh.png)
[English version](docs/screenshots/01-overview-en.png)

**步骤 2 — 环境检测**

![环境检测（中文）](docs/screenshots/02-scan-zh.png)
[English version](docs/screenshots/02-scan-en.png)

`--demo` 内置示例数据：Windows Server 2022（21H2）上 .NET Framework 3.5 与 4.8 均被判定为**受影响**（文件版本低于修复基线）；色块区分风险，并列出 OS 画像、IIS/ASP.NET 状态及每项的判定依据。真实扫描时同一版式展示的是你自己机器的数据。

**老 OS 醒目提醒横幅（无官方补丁，`--demo-legacy`）**

![老 OS 提醒横幅（中文）](docs/screenshots/07-legacy-banner-zh.png)
[English version](docs/screenshots/07-legacy-banner-en.png)

当 `PatchCatalog.IsOutOfSupport` 为真时，主机信息上方出现橙色横幅，内置「老 OS 过渡方案」与「0patch 官方公告」直达链接。`--demo-legacy` 模拟 Windows Server 2012 R2 以预览该状态。

**步骤 3 — 修复方案（按 OS + .NET 版本匹配 KB）**

![修复方案（中文）](docs/screenshots/03-fixplan-zh.png)
[English version](docs/screenshots/03-fixplan-en.png)

**步骤 4 — 执行修复（Windows Update 一键 / 在线 / 离线）**

![执行修复（中文）](docs/screenshots/04-applyfix-zh.png)
[English version](docs/screenshots/04-applyfix-en.png)

**步骤 5 — 复验报告（重新检测并导出）**

![复验报告（中文）](docs/screenshots/05-report-zh.png)
[English version](docs/screenshots/05-report-en.png)

**步骤 6 — 关于页（版本、许可、项目链接）**

![关于页（中文）](docs/screenshots/06-about-zh.png)
[English version](docs/screenshots/06-about-en.png)

## 构建

环境：.NET SDK（本机 10.0.109 验证）+ Windows 上安装的 .NET Framework v4.6.2 引用程序集。

```bash
dotnet build DotNet.NemesIIS.Hot.Fix.sln -c Release
```

预期：**0 Warning / 0 Error**。产物：
- `src/UI/bin/Release/net462/DotNet.NemesIIS.Hot.Fix.exe`（交付这一个文件即可，无需 `.config` 或其它伴随文件）
- `src/Tests/bin/Release/net462/DotNet.NemesIIS.Hot.Fix.Tests.exe`（自测）

## 测试验证

```bash
cd src/Tests/bin/Release/net462
DotNet.NemesIIS.Hot.Fix.Tests.exe                   # 115 项单元/逻辑测试，全部 PASS
DotNet.NemesIIS.Hot.Fix.Tests.exe --smoke           # 真机只读冒烟（中文报告）
DotNet.NemesIIS.Hot.Fix.Tests.exe --smoke --lang=en # 真机只读冒烟（英文报告）
```

测试覆盖：版本数值比较（含 `built by` 后缀、字典序陷阱、各阈值边界）、补丁矩阵全部 OS×分支组合完整性、26H1/26H2 特例、OS 构建号映射、32/64 位注册表视图、多版本共存、文件版本读取失败的保守判定、就地升级纠正分支、IIS 状态、ASP.NET 注册双口径判定（注册表 + applicationHost.config 处理映射三态）、wusa/NDP 安装命令与全部退出码分支（0/3010/1641/1223/5/2359302，其中 1223 覆盖“进程未启动”的真实 UAC 取消场景、2359302 为已安装）、报告结论四分支（受影响/补丁已装待重启/无法判定/安全，全 Unknown 不输出安全结论）、补丁已装但未重启的时间证据判定（GetTickCount64 开机时间 vs 补丁文件写入时间、w3wp 启动早于补丁写入；仅时间不可得时保守退回 CBS/WU 待重启标志）与通用待重启标志误报回归、待重启快照不导出重装方案、端到端扫描与方案生成、报告输出、签名校验失败路径；**OS 覆盖审计回归**：26300/28000 无版本标签按 26H2 保守判定并标记不确定、有标签则精确判定、Server 2025 不被 24H2 标签覆盖、22H2 用构建号消歧、Win11 21H2/22H2/23H2 与旧版 Windows 判为已停服且无 KB、画像不确定时 4.8.1 用保守基线；**本地化专项**：中英键集合完全一致、无 `!!key!!` 漏译占位符、英文词条无中文字符、英文模式下核心判定/报告输出无中文、按系统区域自动选语言。核心逻辑全部通过注入假实现测试，并与 UI 编译同一份源码。

**已通过本机真机冒烟**：正确识别为 26H2 画像、4.8.1 文件版本 `4.8.10011.0` 判定为安全（同时验证了注册表 `4.8.10008` 的误导被正确规避）。冒烟测试接入真实 `WindowsRuntimeRestartInspector` 后进一步确认：本机残留的 `PendingFileRenameOperations` 通用待重启标志不会导致「已装补丁·待重启」误报，报告中改为说明该标志为何被忽略。

### 仍需在真机验证的项（我无法在本机覆盖）

1. 在 Server 2016 / 2019 / 2022 / 2025 各一台上跑 `--smoke`，确认 OS 画像与阈值匹配。
2. 在一台**未打补丁**的 IIS+ASP.NET 机器上确认判定为「受影响」，并测试 ① WUA 一键安装（取决于该机 Windows Update / WSUS 策略）。
3. 从微软更新目录下载一个真实 `.msu`，用模式 ②③ 验证 Authenticode 签名校验通过并能静默安装。
4. 安装后重启，复验确认文件版本达到基线。
5. 在已打补丁但尚未重启整机的 IIS 服务器上运行，确认判定为「已装补丁·待重启」而非「安全」，重启整机后复验转为「安全」。

## 目录结构

```
DotNet.NemesIIS.Hot.Fix.sln
src/
  Core/    # 检测、版本比较、补丁矩阵、下载、签名、安装、报告、双语字符串表（纯逻辑）
  UI/      # WinForms，直接编译 Core 源码 → 单 exe
  Tests/   # 零依赖自测，直接编译 Core 源码 → 测的是同一份逻辑
```

## 版本与发布

- **版本号格式**：`主版本.次版本.年份.MMDD`（与 NewLife.Core / Wangcaisoft.DotNet.Util 同款日期式方案），例如 `1.0.2026.1213`。版本在构建时按 UTC 日期自动生成，写入 exe 的 `AssemblyVersion` / `FileVersion` / `InformationalVersion`；`InformationalVersion` 还会带上 git commit hash。
- **程序图标**：WinForms 图标取自 [Wangcaisoft.DotNet.Util](https://www.nuget.org/packages/Wangcaisoft.DotNet.Util) 的 NuGet 包图标（`logo.128.png`），已转换为多尺寸 `.ico`（16/32/48/64/128）并嵌入单个 exe——构建与运行时仍为**零第三方 NuGet 依赖**。
- **自动发布**：推送 `v*` 标签（如 `git tag v1.0.2026.1213 && git push origin v1.0.2026.1213`）会触发 `.github/workflows/release.yml`：在 Windows runner 上构建→跑自测→把 zip（单 exe + 双语 README + `LICENSE` + 双语截图 `docs/screenshots/` + .NET 3.5 移除指南与 web.config 缓解指南 + SHA256）发布到 **GitHub Releases**。tag 中的版本号会注入 exe，确保 Release 名称与二进制版本一致。
- 本地 `publish/` 目录不再入库，正式二进制只从 GitHub Releases 获取。

```bash
# 手动强制指定版本构建（CI 用同样方式注入 tag 版本）
dotnet build src/UI/DotNet.NemesIIS.Hot.Fix.UI.csproj -c Release -p:AppVersion=1.0.2026.1213
```

## 开源许可

本项目采用 [MIT 协议](LICENSE)，版权所有 (c) 2026 cuiwenyuan。

本项目完全开源，你可以自由审阅源代码、自行编译。若对预编译二进制文件的安全性有疑问，请自行检查代码并从源码编译，无需信任分发包。完整协议文本见 [LICENSE](LICENSE)；同样的说明也显示在工具的「关于」页与欢迎页说明文字中。

## 免责声明

仅用于授权范围内的安全加固。补丁来自微软官方渠道。安装补丁后如怀疑已被入侵，应轮换数据库连接串/API 密钥等机密并排查异常文件与进程。WAF 规则只是临时缓解，不能替代打补丁。
