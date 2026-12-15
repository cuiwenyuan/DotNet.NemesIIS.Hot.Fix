# 从 IIS 移除不再使用的 .NET Framework 2.0 / 3.5

> 🌐 Language / 语言：[English](remove-dotnet35-from-iis.md) | **简体中文**

适用对象：服务器上启用了 .NET Framework 3.5（含 2.0 / 3.0），但业务并没有任何程序依赖它，希望在修复 CVE-2026-142748 时**直接移除攻击面**而不是给老组件打补丁。

> ⚠️ 本文操作涉及系统功能与 IIS 配置，**请先备份、并尽量在测试机上验证**。移除后依赖 .NET 2.0 / 3.0 / 3.5 的程序和部分老版管理组件将无法启动。

## 一、先确认有没有程序在用（最重要）

移除之前务必确认没有业务依赖，否则会造成站点或管理组件无法运行：

1. **看应用程序池**：打开 IIS 管理器 → 「应用程序池」，检查每个池的「.NET CLR 版本」。若有池设为 `v2.0`，先确认其承载的应用是否能迁移到 `v4.0`。
2. **看网站与虚拟目录**：确认没有任何站点/应用仍使用 ASP.NET 2.0 / 3.5 编写的页面、WebService（`.asmx`）或 WCF 3.5 服务。
3. **看管理工具**：部分老版厂商管理控制台、PowerShell 2.0 脚本、老版 SQL Server Management Studio 组件依赖 3.5。
4. **不确定时先别移除**：可以选择保留并打补丁（本工具的「一键修复」即可），把移除作为后续计划。

> 说明：.NET Framework 3.5（含 2.0 / 3.0）与 4.x 是**相互独立**的功能。移除 3.5 **不会**影响已安装的 .NET Framework 4.6.2～4.8.1，4.x 站点照常运行。

## 二、检查当前功能状态

命令行（管理员权限）确认功能是否启用：

```bat
dism /online /get-featureinfo /featurename:NetFx3
```

看到 `State : Enabled` 表示已启用。也可在 Windows 功能界面里查看。

## 三、移除方式（二选一）

### 方式 A：图形界面（推荐给不熟悉命令行的管理员）

**Windows Server（服务器管理器）**

1. 打开「服务器管理器」→「添加角色和功能」。
2. 一路下一步到「功能」页。
3. 展开 **.NET Framework 3.5 功能**，取消勾选 **.NET Framework 3.5（包括 .NET 2.0 和 3.0）**。
4. 点「下一步」→「删除」→ 完成后按提示重启。

**普通 Windows 客户端（控制面板）**

1. 「控制面板」→「程序」→「启用或关闭 Windows 功能」。
2. 取消勾选 **.NET Framework 3.5（包括 .NET 2.0 和 3.0）**。
3. 确定，等待组件卸载并按提示重启。

### 方式 B：命令行 DISM（适合批量/脚本化）

```bat
:: 禁用 .NET Framework 3.5 功能
dism /online /disable-feature /featurename:NetFx3 /Remove
```

- 需要**管理员权限**的命令行。
- `/Remove` 表示同时从组件存储中删除载荷，卸载更彻底（可选，去掉则只关闭功能、保留安装源）。
- 若提示需要安装源（源 files 已被清理时），可挂载系统安装镜像并指定源：

```bat
dism /online /enable-feature /featurename:NetFx3 /Source:X:\sources\sxs /LimitAccess
```

> 执行后按提示重启服务器。

## 四、清理 IIS 中残留的 ASP.NET 2.0 扩展

关闭功能后，IIS 里可能还残留 v2.0 的脚本映射 / ISAPI 筛选器与应用程序池设置。逐项清理：

### 1. 调整应用程序池

IIS 管理器 →「应用程序池」：把原本设为 `v2.0` 的池改为 `v4.0`（若应用兼容），或不再承载托管代码的池改为「无托管代码」。**存在 v2.0 池而不清理，站点会报 503 错误。**

### 2. 取消 ASP.NET 2.0 的脚本映射

用 v2.0 目录里的注册工具移除脚本映射（在管理员命令行执行）：

```bat
%WINDIR%\Microsoft.NET\Framework\v2.0.50727\aspnet_regiis.exe -u
```

> 注意：该命令会移除本机所有站点上指向 ASP.NET 2.0 的脚本映射；若还有站点依赖 2.0 请先迁移。64 位系统若要处理 64 位映射，使用 `Framework64\v2.0.50727` 下的同名工具。

### 3. 检查处理程序映射与 ISAPI 筛选器

在 IIS 管理器中打开目标站点 →「处理程序映射」和「ISAPI 筛选器」，确认没有仍指向 `v2.0.50727\aspnet_isapi.dll` 或 `aspnet_filter.dll` 的条目；有则删除。

也可直接检查配置文件（管理员记事本打开）：

```
%WINDIR%\System32\inetsrv\config\applicationHost.config
```

搜索 `v2.0.50727`，确认 `<handlers>` / `<isapiFilters>` 中没有残留的 2.0 映射。

## 五、重启并复验

1. 重启服务器（或至少执行 `iisreset` 重启 IIS）。
2. 重新运行 **DotNet.NemesIIS.Hot.Fix.exe** 检测：
   - 环境检测页应不再出现 .NET Framework 3.5（2.0.50727）分支；
   - 剩余 4.x 分支按基线正常判定。
3. 再次确认功能状态：

```bat
dism /online /get-featureinfo /featurename:NetFx3
```

应显示 `State : Disabled`。

## 六、需要恢复时（回退）

```bat
dism /online /enable-feature /featurename:NetFx3
```

若提示缺少安装源，按上文 `/Source:` 方式指定镜像源；或在「启用或关闭 Windows 功能」里重新勾选。恢复后如需让 IIS 重新注册 ASP.NET 2.0，可执行：

```bat
%WINDIR%\Microsoft.NET\Framework\v2.0.50727\aspnet_regiis.exe -i
```

## 常见问题

**Q：移除 3.5 会不会影响 .NET 4.x 站点？**
不会。两者是独立功能。只要应用程序池与脚本映射已迁到 v4.0，4.x 站点照常运行。

**Q：`aspnet_regiis -u` 报错或找不到？**
在 .NET 4.x 上微软已不推荐用 aspnet_regiis 管理映射。若该工具不可用，直接在 IIS 管理器里删除 v2.0 的处理程序映射与 ISAPI 筛选器即可，效果相同。

**Q：DISM 提示「请求的该操作需要系统重启」或「正在处理」？**
属正常现象，按提示重启后再查询状态；不要重复执行。若长时间停留在 `Install Pending`，重启即可。

---

相关：本操作对应 [README 的三条处理原则](../README.zh-CN.md) 第 2 条。
