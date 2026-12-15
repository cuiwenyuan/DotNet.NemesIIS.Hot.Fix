# Removing unused .NET Framework 2.0 / 3.5 from IIS

> 🌐 Language: **English** | [Chinese (Simplified)](remove-dotnet35-from-iis.zh-CN.md)

For servers where .NET Framework 3.5 (including 2.0 / 3.0) is enabled but no application depends on it, this guide removes the attack surface outright instead of patching the legacy component when remediating CVE-2026-142748.

> ⚠️ These steps change OS features and IIS configuration. **Back up first, and validate on a test machine where possible.** After removal, applications and some legacy management components that depend on .NET 2.0 / 3.0 / 3.5 will no longer start.

## 1. Check for dependencies first (most important)

Before removing anything, make sure no workload depends on it:

1. **Application pools**: in IIS Manager, open **Application Pools** and check the **.NET CLR version** of each pool. If any pool uses `v2.0`, confirm whether its applications can be moved to `v4.0`.
2. **Sites and virtual directories**: confirm no site still runs ASP.NET 2.0 / 3.5 pages, ASMX WebServices, or WCF 3.5 services.
3. **Management tools**: some older vendor consoles, PowerShell 2.0 scripts, and old SQL Server Management Studio components depend on 3.5.
4. **When in doubt, don't remove**: you can keep the component and patch it instead (use this tool's one-click fix), and treat removal as a follow-up task.

> Note: .NET Framework 3.5 (including 2.0 / 3.0) and 4.x are **independent** features. Removing 3.5 does **not** affect an installed .NET Framework 4.6.2–4.8.1; 4.x sites keep running.

## 2. Check the current feature state

From an elevated command prompt:

```bat
dism /online /get-featureinfo /featurename:NetFx3
```

`State : Enabled` means the feature is on. You can also check it in the Windows Features dialog.

## 3. Remove it (pick one method)

### Method A: graphical UI (recommended if you are not comfortable with the command line)

**Windows Server (Server Manager)**

1. Open **Server Manager** → **Add roles and features**.
2. Step through to the **Features** page.
3. Expand **.NET Framework 3.5 Features** and clear **.NET Framework 3.5 (includes .NET 2.0 and 3.0)**.
4. Click **Next** → **Remove**, then reboot when prompted.

**Windows client (Control Panel)**

1. **Control Panel** → **Programs** → **Turn Windows features on or off**.
2. Clear **.NET Framework 3.5 (includes .NET 2.0 and 3.0)**.
3. Click OK, wait for the component to be removed, and reboot.

### Method B: DISM command line (for batch / scripted rollout)

```bat
:: Disable the .NET Framework 3.5 feature
dism /online /disable-feature /featurename:NetFx3 /Remove
```

- Run from an **elevated** command prompt.
- `/Remove` also deletes the payload from the component store for a more complete removal (optional; omit it to disable only while keeping the source files).
- If DISM asks for source files, mount the OS installation media and specify the source:

```bat
dism /online /enable-feature /featurename:NetFx3 /Source:X:\sources\sxs /LimitAccess
```

> Reboot the server when prompted.

## 4. Clean up leftover ASP.NET 2.0 extensions in IIS

After the feature is disabled, stale v2.0 script maps / ISAPI filters and application-pool settings may remain. Clean them up one by one:

### 4.1 Adjust application pools

In IIS Manager → **Application Pools**: change pools set to `v2.0` to `v4.0` (if the application is compatible), or to **No managed code** if they serve no managed content. **Leaving a v2.0 pool behind causes HTTP 503 errors.**

### 4.2 Unregister ASP.NET 2.0 script maps

Run the v2.0 registration tool from an elevated command prompt:

```bat
%WINDIR%\Microsoft.NET\Framework\v2.0.50727\aspnet_regiis.exe -u
```

> This removes ASP.NET 2.0 script maps across all sites on the machine; migrate any site that still depends on 2.0 first. On 64-bit systems, use the tool under `Framework64\v2.0.50727` to handle 64-bit mappings.

### 4.3 Check handler mappings and ISAPI filters

In IIS Manager, open each site → **Handler Mappings** and **ISAPI Filters**, and confirm there are no entries still pointing at `v2.0.50727\aspnet_isapi.dll` or `aspnet_filter.dll`. Delete any that remain.

You can also inspect the config file directly (open with an elevated editor):

```
%WINDIR%\System32\inetsrv\config\applicationHost.config
```

Search for `v2.0.50727` and confirm `<handlers>` / `<isapiFilters>` contain no leftover 2.0 mappings.

## 5. Reboot and re-verify

1. Reboot the server (or at least run `iisreset`).
2. Run **DotNet.NemesIIS.Hot.Fix.exe** again:
   - the detection tab should no longer list a .NET Framework 3.5 (2.0.50727) branch;
   - remaining 4.x branches are judged normally against their baselines.
3. Confirm the feature state again:

```bat
dism /online /get-featureinfo /featurename:NetFx3
```

It should report `State : Disabled`.

## 6. How to roll back

```bat
dism /online /enable-feature /featurename:NetFx3
```

If source files are missing, supply them with `/Source:` as shown above, or re-check the feature in "Turn Windows features on or off". After restoring, re-register ASP.NET 2.0 with IIS if needed:

```bat
%WINDIR%\Microsoft.NET\Framework\v2.0.50727\aspnet_regiis.exe -i
```

## FAQ

**Q: Will removing 3.5 break my .NET 4.x sites?**
No. They are independent features. As long as application pools and script maps have been moved to v4.0, 4.x sites keep running.

**Q: `aspnet_regiis -u` fails or is missing?**
Microsoft no longer recommends aspnet_regiis for managing mappings on .NET 4.x. If the tool is unavailable, delete the v2.0 handler mappings and ISAPI filters directly in IIS Manager — the result is the same.

**Q: DISM says a reboot is required, or stays "in progress"?**
That is normal. Reboot and query the state again rather than re-running. If it stays at `Install Pending` for a long time, a reboot resolves it.

---

Related: the [three key principles in the README](../README.md) (principle 2).
