# Interim Options for NemesIIS on Out-of-Support OSes (Server 2008 / 2012 family)

> 🌐 Language: **English** | [简体中文](legacy-os-options.zh-CN.md)

This document collects options to evaluate for **Windows Server 2008 / 2008 R2 / 2012 / 2012 R2** and other systems for which Microsoft's 2026-12-08 update **published no patch**.

> ⚠️ **Read the boundaries first**
>
> 1. **There is no official Microsoft patch and no new ESU extension for these OSes**: ESU for Server 2008/2008 R2 ended in January 2023 (Premium Assurance in January 2026), and ESU for Server 2012/2012 R2 ended on 2026-10-13. Upgrading to a supported OS remains the permanent fix.
> 2. Everything below — third-party micropatches, ACL/request-filtering controls, and RASP/WAF — is an **interim measure**, not an official Microsoft fix. Out-of-support OSes also carry other unpatched risks; do not drop the migration plan.
> 3. Test every change on a staging machine and keep a rollback plan. If compromise is suspected, isolate the host, preserve logs, and rotate `machineKey` and database connection strings / API secrets.

## Options at a glance

| Option | Patches the runtime? | Covers legacy OS | Nature | When to use |
|---|---|---|---|---|
| **0patch micropatches** | ✅ Real in-memory patch | 2008 R2 / 2012 / 2012 R2 (including no-ESU), Win7 / Win10 1803·1809 | Third-party commercial (PRO/ENT) | Cannot stop/decommission, need a real patch without official updates |
| **Carrier ACL DENY + IIS Request Filtering + interception module** | ❌ Breaks the exploit chain | 2012 R2 etc. | Open-source 3-layer mitigation | Short-term containment on controlled servers |
| **Microsoft Step 4 temporary controls** | ❌ Reduces exposure | Applicable | Official mitigation guidance | Restrict source IPs / WAF rules / disable legacy path handling |
| **RASP / WAF / IPS virtual patching** | ❌ Perimeter blocking | 360 RASP explicitly covers out-of-support OSes; Alibaba Cloud IPS rule `41000616` | Commercial security products | Existing security appliances or host agents |
| **Upgrade to a supported OS** | ✅ Official permanent fix | — | Root solution | The eventual target whenever feasible |

## Option 1: 0patch third-party micropatches (the only patch-level interim option)

ACROS Security's **0patch** released a micropatch for CVE-2026-142748 on 2026-12-10, followed by one for CVE-2026-105519 (the IIS out-of-band update) on 2026-12-13:

- **Coverage**: Windows Server 2008 R2 / 2012 / 2012 R2 (**ESU not required**), Windows 7, Windows 10 1803/1809 and other out-of-support versions; verify against 0patch's official list.
- **Prerequisite**: the machine must be at the corresponding Windows Update baseline (micropatches are built for specific binary versions) and run the 0patch Agent for delivery.
- **License**: **0patch PRO / ENT (paid)** — neither free tier nor an official Microsoft update.
- **Note**: verify that the patched binary versions match 0patch's list and test business compatibility first. This tool's file-version check **does not** treat a 0patch micropatch as meeting the official Microsoft baseline; track micropatched hosts separately in your asset inventory rather than overriding the verdict.

Reference: https://support.0patch.com/hc/en-us/articles/41809773803282-Patches-for-CVE-2026-142748-NemesIIS-and-CVE-2026-105519

## Option 2: Three-layer custom mitigation (open-source script approach)

Exemplified by `ninjaminjax/cve-2026-142748-nemesiis-win2012r2-fix`:

1. **Cut off the carrier (precise, low risk)**: set a **DENY ACE** for `IIS_IUSRS` / `NETWORK SERVICE` on system-shipped carrier files such as `WinSxS\*aspnet_webadmin*\default.aspx`. This breaks the step where the exploit reaches an `.aspx` file in a system directory, without affecting normal application sites.
2. **IIS Request Filtering**: in `applicationHost.config`, deny requests containing `%e2%80%9d`, `%e2%80%a8`, `aspnet_webadmin`, or `WinSxS` (Unicode curly quotes and path-traversal markers).
3. **Custom `IHttpModule` audit/interception**: block suspicious requests in `BeginRequest` and log to the Windows Event Log (e.g. event ID 142748) to detect scanning and exploitation attempts.

> This is mitigation, not a patch. Overly strict filtering rules can break legitimate URLs — monitor logs before enforcing denies.

## Option 3: Microsoft Step 4 temporary controls

Microsoft's 2026-12-11 security blog, Step 4, for "no update available":

- **Restrict access**: use IIS IP Security / firewall / WAF so only trusted sources reach exposed ASP.NET sites;
- **Azure WAF custom rules** matching the exploitation pattern;
- **Step 4c configuration controls**: disable legacy path handling and URL line pragmas — exact `web.config` settings are in [Temporarily mitigating NemesIIS with Web.Config](web-config-mitigation.md) (effective for CLR 4.0; `UseLegacyPathHandling` does not apply to .NET 3.5, while `urlLinePragmas="false"` does).

Reference: https://www.microsoft.com/en-us/security/blog/2026/12/11/critical-asp-net-iis-vulnerabilities-exploitation-mitigation-microsoft-defender-guidance

## Option 4: RASP / WAF / IPS virtual patching

- **360 RASP**: IIS-module-embedded interception, explicitly covering out-of-support OSes, with hot-reloadable rules and no full server reboot;
- **Alibaba Cloud WAF / Cloud Firewall IPS**: virtual patch rule ID `41000616`;
- **Qi-Anxin and similar**: configure their official CVE-2026-142748 signatures / virtual patches.

Perimeter controls only block known exploit patterns; they do not remove the vulnerable code on the host. Combine with Option 1 or 2 where possible.

## Selection guide

| Scenario | Recommended combination |
|---|---|
| Cannot stop the service or migrate soon, willing to buy third-party support | **0patch micropatches** + Option 3 access restriction + log monitoring |
| No budget, controlled in-house servers | **Option 2 carrier ACL DENY** + `web.config` mitigation + WAF / access restriction |
| Commercial security stack already deployed | **RASP/IPS virtual patch** + carrier ACL DENY |
| Any scenario, eventual target | **Migrate to a supported OS** (e.g. Server 2022 / 2025), apply all official updates, and reboot the entire server |

## Related documents

- [Three key principles](../README.md)
- [Temporarily mitigating NemesIIS with Web.Config](web-config-mitigation.md)
- [Removing unused .NET Framework 2.0 / 3.5 from IIS](remove-dotnet35-from-iis.md)
