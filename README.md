# DotNet.NemesIIS.Hot.Fix

> 🌐 Language / 语言: **English** | [简体中文](README.zh-CN.md)

A no-install, portable detection and remediation tool for **CVE-2026-142748 (NemesIIS)** on Windows (works on both servers and clients).

- Vulnerability: code injection in the IIS + classic ASP.NET (.NET Framework) runtime compilation pipeline; CVSS 9.8, unauthenticated remote code execution.
- Affected: .NET Framework 3.5 / 4.6.2 / 4.7 / 4.7.1 / 4.7.2 / 4.8 / 4.8.1.
- **Not affected**: .NET Framework 4.5 / 4.5.1 / 4.5.2, 4.6 / 4.6.1, ASP.NET Core, .NET 5+. See the dedicated section "Out of Patch Scope / Not Affected" below.
- Form factor: a single `DotNet.NemesIIS.Hot.Fix.exe`, WinForms UI, no installer, double-click to run.
- Dependencies: **zero third-party NuGet** (even `Wangcaisoft.DotNet.Util` is not used); only .NET Framework BCL + Win32 P/Invoke.

## The correct detection criterion (the core of this tool)

Determining whether a system is patched **must be based on the file version**, not the registry `Version` string (the latter is a runtime version and can mislead — we observed a machine whose registry showed `4.8.10008` while the file version was `4.8.10011.0`).

| Branch | Criterion file | Fixed baseline |
|---|---|---|
| 4.8.1 | `%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\System.Web.dll` | 4.8.9366.0 (**only Win11 26H2: 4.8.10011.0**) |
| 4.8 | same as above | 4.8.4813.0 |
| 4.6.2~4.7.2 | same as above | 4.7.4152.0 |
| 3.5 | `%WINDIR%\Microsoft.NET\Framework64\v2.0.50727\mscorwks.dll` | 2.0.50727.9192 (.9077 for 1809/2019; .8990 for 1607/2016) |

The registry `Release` value is used **only to identify the major branch** (4.6.2/4.7/4.7.2/4.8/4.8.1), never to decide whether a patch is installed. The common `built by: xxxx` suffix in `FileVersion` is stripped automatically before numeric comparison.

## OS coverage (against Microsoft's official 2026-12-08 matrix)

The tool identifies the OS via `DisplayVersion` (marketing version label, preferred) + `CurrentBuild` (build number, fallback); both clients and servers are covered. Every OS in the official matrix is supported:

| OS covered officially | Profile | 4.8.1 baseline | KB |
|---|---|---|---|
| Windows 11 26H2 | Win11_26H2 | 4.8.10011.0 | 5137299 |
| Windows 11 26H1 | Win11_26H1 | 4.8.9366.0 | 5137297 |
| Windows 11 24H2 / 25H2 / Server 2025 | merged profile | 4.8.9366.0 | 5137282 |
| Windows Server 2022 | Server2022 | 4.8.9366.0 | 5137284 / 5137287 |
| Windows 10 21H2 / 22H2 | individual profiles | 4.8.9366.0 | 5137285 / 5137288 |
| Windows 10 1809 / Server 2019 | merged profile | — (4.8→5137289) | 5137290 |
| Windows 10 1607 / Server 2016 | merged profile | — (4.8→5137295) | 5134786 |

> ⚠️ **Out of patch scope (read this)**: see the dedicated section below. For the following cases the tool **will not offer a patch plan or a wrong KB** — follow the on-screen guidance instead.

**False-negative protection** (from the coverage audit):
- When `DisplayVersion` is missing, build ≥26300 (including the 28000+ range of 26H1) is judged by the **strictest 26H2 baseline** and flagged as "profile uncertain" — better a false positive than a missed detection;
- Windows Server is not overridden by `DisplayVersion` (prevents Server 2025 from being misread as "24H2");
- Client labels shared by 22H2/21H2 are disambiguated by build number to tell Win10 from Win11.

> Note: the observed build number of Windows 11 26H2 (26300) is lower than the "28000+" Microsoft states for 26H1 — version labels and build numbers are not strictly monotonic, which is exactly why `DisplayVersion` must take priority and ambiguous builds be handled conservatively.

## ⚠️ Out of Patch Scope / Not Affected (read this)

The tool **only offers patch plans for environments on the official affected list**. The following cases are outside this vulnerability's remediation scope; the tool will state this clearly and **will not offer another OS's wrong KB or pretend "patched"**.

### 1. .NET versions not affected by this vulnerability

Cross-verified against multiple authoritative sources (Ruijie Security SkyLab, InfoSec Monkey, Decryption Digest, MSRC), the affected list is **3.5** and **4.6.2–4.8.1**. The following versions are **not affected**:

| .NET version | Affected? | How the tool handles it |
|---|---|---|
| **4.5 / 4.5.1 / 4.5.2** | ❌ Not affected | Not reported as an affected branch |
| **4.6 / 4.6.1** | ❌ Not affected | Same as above (the vulnerability starts at 4.6.2) |
| ASP.NET Core / .NET 5 / 6 / 7 / 8 / 9+ | ❌ Not affected | Not applicable (the flaw exists only in the classic ASP.NET / .NET Framework runtime compilation pipeline) |

**Direct answer about .NET Framework 4.5**:

- **The 4.5 family is not affected by CVE-2026-142748.** Official and third-party analyses all give the affected range as "3.5 and 4.6.2 onward" — 4.5/4.5.1/4.5.2 are not in it. The code follows the same rule: `ResolveBranchFromRelease` returns `null` for `Release` values below 4.6.2, so they are not included as affected branches.
- **But "not affected by this CVE" is by no means "secure"**: 4.5 / 4.5.1 reached end of support on 2016-01-12, and 4.5.2 on 2022-04-26; **Microsoft no longer provides any security updates for them**. If a server still runs the 4.5 family, it needs no patch for this CVE specifically, but should be migrated to 4.8 / 4.8.1 as soon as possible.
- Also note: .NET Framework installs **in place** — after installing 4.8, the registry `Release` reflects 4.8 rather than staying at 4.5. So if detection shows 4.5, it is usually an older or un-upgraded environment; verify against the actual machine.

### 2. Affected operating systems with no patch in this update (out of support)

These OSes are within the vulnerability's scope, but Microsoft's 2026-12-08 update **published no patch for them**, so **there is nothing to install**:

| Operating system | Status | How the tool handles it |
|---|---|---|
| Windows 11 21H2 / 22H2 / 23H2 | Out of support, no update in the official matrix | Reports "out of support, no patch available", blocks the fix action, offers no wrong KB |
| Windows Server 2008 / 2008 R2 / 2012 / 2012 R2 | Out of support (ESU for Server 2012/2012 R2 ended 2026-10-13) | Same as above; recommends upgrading the OS or adding WAF-style mitigation |
| Early Windows 10 versions (1507 / 1511 / 1703 / 1709 / 1803, etc.) | Out of support | Same as above (note: 1607 / Server 2016 are still covered, see the table above) |
| Unrecognizable build / ambiguous profile | Indeterminate | Judged by the strictest baseline conservatively (false positive over missed detection), flagged "profile uncertain" in the report |

> For these systems, the only permanent fix is **upgrading to a supported OS**; perimeter protection (WAF/IPS signatures) is only a temporary mitigation, not a replacement for upgrading.

### 3. Other cases outside remediation scope

- **IIS not installed or classic ASP.NET not enabled**: no HTTP attack surface. The tool still reports framework version status, but notes the limited exposure in the risk description; patching the framework components is still recommended.
- **ASP.NET Core / .NET 5+ applications**: not affected, no action needed.
- **Not a single-product issue**: Exchange, SharePoint and other products using the same ASP.NET code path are affected too and should be reviewed (this tool covers framework-level detection; product-specific upgrades are handled separately).

## Features

1. **Environment detection**: OS profile, installed .NET branches, IIS/ASP.NET status, with severity color blocks.
2. **Dynamic plans**: matches the Microsoft 2026-12-08 cumulative-update KB by "OS + .NET version" (including the 26H1/26H2 special cases).
3. **Three remediation modes**:
   - ① **Windows Update one-click install** (recommended): WUA COM late binding, search-and-install by KB, no manual download;
   - ② Online download of the patch → verify Microsoft signature → silent install (paste an official direct link);
   - ③ Offline import of a local package → verify signature → silent install (for network-isolated servers).
4. **Privilege model**: detection needs no elevation; UAC elevation only when installing.
5. **Re-verification report**: one-click re-scan and export a text report.
6. **Bilingual (EN/ZH)**: one EXE with two built-in string tables, switchable anytime from the bottom-right corner; default follows the system UI culture. You can also force a language on the command line: `DotNet.NemesIIS.Hot.Fix.exe --lang=en` / `--lang=zh`. Switching languages does not lose logs, scan results, or the current step.

## Build

Environment: .NET SDK (verified on 10.0.109 locally) + .NET Framework v4.6.2 reference assemblies installed on Windows.

```bash
dotnet build DotNet.NemesIIS.Hot.Fix.sln -c Release
```

Expected: **0 Warning / 0 Error**. Outputs:
- `src/UI/bin/Release/net462/DotNet.NemesIIS.Hot.Fix.exe` (deliver this single file; the `.config` beside it may be included too)
- `src/Tests/bin/Release/net462/DotNet.NemesIIS.Hot.Fix.Tests.exe` (self-test)

## Tests

```bash
cd src/Tests/bin/Release/net462
DotNet.NemesIIS.Hot.Fix.Tests.exe                   # 89 unit/logic tests, all PASS
DotNet.NemesIIS.Hot.Fix.Tests.exe --smoke           # read-only real-machine smoke test (Chinese report)
DotNet.NemesIIS.Hot.Fix.Tests.exe --smoke --lang=en # read-only real-machine smoke test (English report)
```

Coverage: numeric version comparison (including the `built by` suffix, lexicographic-order trap, all threshold boundaries), completeness of every OS×branch combination in the patch matrix, 26H1/26H2 special cases, OS build-number mapping, 32/64-bit registry views, side-by-side versions, conservative handling of file-version read failures, branch correction on in-place upgrade, IIS status, wusa/NDP install commands and all exit-code branches (0/3010/1641/1223/5), end-to-end scan and plan generation, report output, signature-verification failure paths; **OS coverage audit regression**: builds 26300/28000 without a version label judged by the conservative 26H2 baseline and flagged uncertain, precise judgement when a label is present, Server 2025 not overridden by a 24H2 label, 22H2 disambiguated by build number, Win11 21H2/22H2/23H2 and legacy Windows judged out of support with no KB, conservative baseline for 4.8.1 when the profile is uncertain; **localization**: identical EN/ZH key sets, no `!!key!!` missing-translation placeholders, no Chinese characters in English entries, no Chinese in core verdict/report output under English mode, automatic language selection from the system culture. All core logic is tested via injected fakes and compiled from the same source as the UI.

**Local real-machine smoke test passed**: correctly identified as the 26H2 profile, 4.8.1 file version `4.8.10011.0` judged as safe (this also verified that the misleading registry value `4.8.10008` is correctly avoided).

### Items still requiring real-machine verification (not coverable locally)

1. Run `--smoke` on one machine each of Server 2016 / 2019 / 2022 / 2025 to confirm OS profile and baseline matching.
2. On an **unpatched** IIS+ASP.NET machine, confirm the verdict is "Vulnerable" and test ① WUA one-click install (subject to that machine's Windows Update / WSUS policy).
3. Download a real `.msu` from the Microsoft Update Catalog and use modes ②③ to verify Authenticode signature validation passes and silent install works.
4. Reboot after install and re-verify the file version has reached the baseline.

## Project structure

```
DotNet.NemesIIS.Hot.Fix.sln
src/
  Core/    # detection, version comparison, patch matrix, download, signature, install, report, bilingual string table (pure logic)
  UI/      # WinForms, compiles Core sources directly → single exe
  Tests/   # zero-dependency self-test, compiles Core sources directly → tests the same logic
```

## Disclaimer

For authorized security hardening only. Patches come from official Microsoft channels. If compromise is suspected after patching, rotate secrets such as database connection strings and API keys, and investigate anomalous files and processes. WAF rules are only a temporary mitigation and are no substitute for patching.
