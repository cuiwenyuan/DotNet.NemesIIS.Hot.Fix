# 已停止支持 OS 上的 NemesIIS 过渡方案（Server 2008 / 2012 系列）

> 🌐 语言：**简体中文** | [English](legacy-os-options.md)

本文面向 **Windows Server 2008 / 2008 R2 / 2012 / 2012 R2** 等微软 2026-12-08 更新**未提供补丁**的系统，汇总除"升级 OS"之外的可评估选项。

> ⚠️ **先说清楚边界**
>
> 1. **微软官方口径下，这些系统没有官方补丁、也没有新的 ESU 延期**：Server 2008/2008 R2 的 ESU 已于 2023-01 结束（Premium Assurance 于 2026-01 结束），Server 2012/2012 R2 的 ESU 已于 2026-10-13 结束。根治办法仍是升级到受支持的 OS。
> 2. 下文列出的**第三方微补丁、ACL/请求过滤与 RASP/WAF 均为过渡措施**，不是微软官方修复；停服 OS 本身还承载其它未修补风险，迁移计划不应因此取消。
> 3. 任何改动先在测试机验证并保留回滚方案；如怀疑已被入侵，先隔离取证、轮换 `machineKey` 与数据库连接串/密钥。

## 选项一览

| 方案 | 能否修补运行时 | 覆盖老 OS | 性质 | 适用情况 |
|---|---|---|---|---|
| **0patch 微补丁** | ✅ 内存级真实修补 | 2008 R2 / 2012 / 2012 R2（含 no-ESU）、Win7 / Win10 1803·1809 | 第三方商业（PRO/ENT） | 不能停机迁移、需要真实修补又拿不到官方更新 |
| **载体 ACL DENY + IIS 请求过滤 + 拦截模块** | ❌ 切断利用链 | 2012 R2 等 | 开源三层自定义缓解 | 短期止血、可控自有服务器 |
| **微软 Step 4 临时控制** | ❌ 缩小暴露面 | 适用 | 官方缓解指引 | 限制来源 IP / WAF 规则 / 关闭旧版路径处理 |
| **RASP / WAF / IPS 虚拟补丁** | ❌ 边界拦截 | 360 RASP 明确含停服系统；阿里云 IPS 规则 ID `41000616` | 商业安全产品 | 有安全设备或主机 Agent 的现成环境 |
| **升级到受支持 OS** | ✅ 官方根治 | — | 根本解决 | 有条件时的最终目标 |

## 选项一：0patch 第三方微补丁（唯一"补丁级"过渡）

ACROS Security 的 **0patch** 于 2026-12-10 为 CVE-2026-142748 发布了微补丁，2026-12-13 又补发 CVE-2026-105519（IIS 带外更新对应漏洞）微补丁：

- **覆盖**：Windows Server 2008 R2 / 2012 / 2012 R2（**不要求 ESU**）、Windows 7、Windows 10 1803/1809 等停服版本；具体以 0patch 官方支持列表为准。
- **前置条件**：系统需安装到对应基线的 Windows Update（微补丁基于特定二进制版本打补丁），由 0patch Agent 在线投放。
- **授权**：属于 **0patch PRO / ENT 付费档**，不是免费版，也不是微软官方更新。
- **注意**：部署前确认受补丁的 `System.Web.dll` / `aspnet_isapi.dll` 等二进制版本与官方清单一致，并在测试机验证业务兼容性；本工具的文件版本判定**不会**把 0patch 微补丁识别为微软官方修复基线，请不要因为装了微补丁就强制改判定结果，而应在资产台账中单独标注。

参考：https://support.0patch.com/hc/en-us/articles/41809773803282-Patches-for-CVE-2026-142748-NemesIIS-and-CVE-2026-105519

## 选项二：三层自定义缓解（开源脚本思路）

以 `ninjaminjax/cve-2026-142748-nemesiis-win2012r2-fix` 为代表，三层叠加、改动可控：

1. **切断载体（低风险、精准）**：对 `WinSxS\*aspnet_webadmin*\default.aspx` 等随系统分发的 `.aspx` 载体文件，给 `IIS_IUSRS` / `NETWORK SERVICE` 设置 **DENY ACE**（拒绝读取/执行）。这直接切断攻击链命中系统目录内 `.aspx` 文件的环节，且不影响正常业务站点。
2. **IIS 请求过滤**：在 `applicationHost.config` 的请求过滤规则中拒绝含 `%e2%80%9d`、`%e2%80%a8`、`aspnet_webadmin`、`WinSxS` 的请求（Unicode 弯引号与路径穿越特征）。
3. **自定义 `IHttpModule` 审计拦截**：在 `BeginRequest` 中拦截可疑请求并写 Windows 事件日志（如事件 ID 142748），便于发现扫描与尝试行为。

> 该方案是缓解而非补丁；第 2 层规则过严可能误伤正常 URL，务必先观察日志再启用拒绝动作。

## 选项三：微软官方 Step 4 临时控制

微软 2026-12-11 安全博客的 Step 4 针对"暂无更新可用"给出：

- **限制访问**：用 IIS IP Security / 防火墙/WAF 只允许可信来源访问暴露 ASP.NET 的站点；
- **Azure WAF 自定义规则**拦截利用特征；
- **Step 4c 配置控制**：关闭 legacy path handling 与 URL line pragmas —— 具体 `web.config` 写法见 [用 Web.Config 临时缓解 NemesIIS](web-config-mitigation.zh-CN.md)（对 CLR 4.0 有效，对 .NET 3.5 的 `UseLegacyPathHandling` 无效，但 `urlLinePragmas="false"` 对 3.5 有效）。

参考：https://www.microsoft.com/en-us/security/blog/2026/12/11/critical-asp-net-iis-vulnerabilities-exploitation-mitigation-microsoft-defender-guidance

## 选项四：RASP / WAF / IPS 虚拟补丁

- **360 RASP**：以 IIS 模块内嵌拦截，明确包含停服系统，规则可热加载、无需重启整机；
- **阿里云 WAF / 云防火墙 IPS**：虚拟补丁规则 ID `41000616`；
- **奇安信等**：按其官方 CVE-2026-142748 特征库/虚拟补丁配置。

边界防护只能拦截已知利用特征，不能消除主机上的漏洞代码；建议与选项一/二叠加。

## 选择建议

| 场景 | 建议组合 |
|---|---|
| 不能停机、短期无法迁移，且愿意采购第三方支持 | **0patch 微补丁** + 选项三限制访问 + 监控日志 |
| 无预算、自有可控服务器 | **选项二载体 ACL DENY** + `web.config` 缓解 + WAF/访问限制 |
| 已上线商业安全设备 | **RASP/IPS 虚拟补丁** + 载体 ACL DENY |
| 任意场景的最终目标 | **迁移到受支持 OS**（如 Server 2022 / 2025）并打齐官方更新、重启整机 |

## 相关文档

- [三条处理原则](../README.zh-CN.md)
- [用 Web.Config 临时缓解 NemesIIS](web-config-mitigation.zh-CN.md)
- [从 IIS 移除不再使用的 .NET Framework 2.0 / 3.5](remove-dotnet35-from-iis.zh-CN.md)
