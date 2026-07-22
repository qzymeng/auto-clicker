# 项目交接说明

## 1. 当前任务目标

AutoFlow 的 **Milestone 11C：绿色版发布与稳定性验证** 已完成实现并通过用户手动验收。统一数据路径、Schema 迁移与升级备份、产品诊断、异常恢复、绿色版发布脚本和稳定性验证均已落地；Milestone 11 产品化工作已完成。

用户长期协作要求：按 `开发文档.md` 逐步开发；在根目录维护 `开发进度.md`；小功能可合并测试，高风险功能需要暂停手测；每次用户确认测试成功后更新进度并提交一次 Git；提交主题使用中文 Conventional Commit；不要创建与项目无关的独立输出文档。

## 2. 项目当前状态

项目是 .NET 10 WPF 桌面自动化工具，目前可以构建和运行。Milestone 1～10 已开发、手动验收并提交，已具备基础工程、配置、国际化、日志底座、键鼠输入、动作模型与执行引擎、动作编辑器、预设导入导出、全局录制、窗口绑定、多显示器坐标、动作坐标可视化、正式执行、目标等待恢复、执行浮窗、执行日志与失败截图和定时任务。

Milestone 11C 已实现并完成手动验收。最近一次完整验证：格式化成功；单节点构建 0 警告、0 错误；270/270 测试通过。

- 当前分支：`main`
- Milestone 10 提交：`6a3b883 feat(scheduling): 完成定时任务调度系统`
- Milestone 11A 提交：`be01648 feat(product): 完成系统托盘与设置基础功能`
- Milestone 11B：已验收，提交状态以 `git log -1` 和 `git status --short` 的实时输出为准
- Milestone 11C：已验收，提交状态以 `git log -1` 和 `git status --short` 的实时输出为准
- README：仓库当前没有 README；以 `开发文档.md`、`AGENTS.md`、`CLAUDE.md`、`开发进度.md` 为准

## 3. 已完成的工作

### 已提交功能

- 建立 Core/App/Windows/Storage/Infrastructure/Tests 分层的 WPF 解决方案。
- 完成异步双格式基础日志、本地 JSON 配置和简体中文国际化框架。
- 完成 `SendInput` 键鼠底层、动作模型、等待/循环/失败策略、暂停/继续/单步/停止。
- 完成动作编辑、层级拖放、条件属性、按键捕获、位置选择和坐标可视化拖动修改。
- 完成预设保存、Schema 1→4 迁移、导入导出、未保存检查和预设列表。
- 完成全局键鼠录制、权限边界、倒计时、录制悬浮窗和录制动作组追加。
- 完成全局/窗口存在/窗口绑定三种模式、多显示器与客户区坐标、前台窗口约束和目标等待自动恢复。
- 完成正式执行浮窗、动作路径自动避让、浮窗自动隐藏、完整进度显示和默认忽略易变窗口标题。
- 完成执行日志（task.log/execution.jsonl/execution.json）、失败虚拟桌面截图（GDI BitBlt + WPF PNG）、自动清理过期日志和超量截图。
- 完成预设列表页运行按钮（复用编辑器执行流程）、编辑器显示器可用性实时验证（红色高亮）。
- 完成定时任务系统（Core 调度引擎、Storage JSON 持久化、App 冲突弹窗、定时任务管理页面和执行记录）。
- 完成产品化 11A（设置页面、系统托盘、关闭行为、托盘任务控制、当前用户登录启动和 `--autostart` 隐藏启动）。
- 完成产品化 11B（七项可配置全局快捷键、事务式冲突回滚、统一执行预检、错误对话框和后台托盘通知）。
- 完成产品化 11C（统一数据根目录、Schema 升级与备份、产品诊断、异常恢复和 1.0.0 绿色版发布验证）。

### 已完成并验收的 Milestone 10、11A、11B 与 11C

- Core 定义 `ScheduleConfiguration` 模型（Once/Daily/Weekly/Interval 四种类型）、`ScheduleKind` 枚举。
- Core 定义 `IScheduleRepository` 持久化契约、`IScheduleRunner` 执行契约、`IBootStartupService` 开机启动契约。
- Core 实现 `ScheduleCalculator`（到期判定、下次执行时间计算、调度描述生成）。
- Core 实现 `ScheduleEngine`（30 秒轮询 Timer、到期触发、Once 执行后自动禁用、诊断日志）。
- Storage 实现 `JsonScheduleRepository`（`Config/schedules.json`、损坏文件备份、不可写目录降级到 LocalAppData）。
- Windows 实现 `CurrentUserStartupService`，通过当前用户 `HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Run` 注册/注销登录启动，无需管理员权限。
- App 实现 `ScheduleRunnerService`（加载预设、协调冲突弹窗、await 执行、诊断日志）。
- App 实现 `SchedulePageView`（列表、新建、编辑、删除、启用禁用）和 `ScheduleEditDialog`（预设选择、调度类型切换、时间/星期/间隔配置）。
- App 在 `MainWindow` 启动调度引擎，冲突弹窗不自动超时。
- App 处理 `--autostart` 启动参数。
- Core 测试覆盖：调度配置 JSON 往返（4 项）、`ScheduleCalculator` 到期判定（16 项）、`ScheduleEngine` 触发与冲突（5 项）、`JsonScheduleRepository` CRUD 与损坏隔离（8 项）。
- Core 定义七项快捷键命令、默认组合、配置模型和纯校验，并提供阻断/警告/信息三级执行预检报告。
- Windows 使用 `RegisterHotKey` 事务式替换全部组合，失败时恢复旧集合；输入框聚焦期间以低层 Hook 只捕获下一组组合且不抑制其他输入。
- App 将快捷键路由到任务、录制与坐标拾取流程；手动、快捷键和定时入口统一使用预检，后台失败通过托盘通知。
- 统一错误对话框提供友好摘要、建议、可展开技术详情、复制详情和打开日志目录。
- Storage 一次解析便携/本机用户数据根目录，并统一注入配置、预设、调度、日志、执行日志与备份服务。
- 配置和调度使用 Schema 2，支持高版本拒绝、原子迁移、损坏隔离及升级前 Config/Presets 一致备份。
- 设置页提供关于与诊断信息、复制诊断、打开数据目录和手动 ZIP 数据备份。
- 异常会话标记与全局异常日志边界支持下次启动一次性恢复提示，不恢复或补跑任务。
- 发布脚本生成 AutoFlow 1.0.0 win-x64 self-contained 多文件 ZIP、manifest、SHA-256，并运行无输入冒烟测试。

## 4. 文件变更说明

以下列出 Milestone 10、11A、11B 和 11C 的关键文件；提交后的实际状态以 Git 命令为准。

### 新增文件

- `AutoFlow.Core/Scheduling/ScheduleKind.cs`：调度类型枚举（Once/Daily/Weekly/Interval）。
- `AutoFlow.Core/Scheduling/ScheduleConfiguration.cs`：调度配置模型（预设 ID、类型、时间、星期、间隔、启用状态）。
- `AutoFlow.Core/Scheduling/IScheduleRepository.cs`：调度持久化契约（CRUD）。
- `AutoFlow.Core/Scheduling/IScheduleRunner.cs`：调度执行契约（TryExecuteAsync）。
- `AutoFlow.Core/Scheduling/IBootStartupService.cs`：开机启动契约（Register/Unregister/IsRegistered）。
- `AutoFlow.Core/Scheduling/ScheduleCalculator.cs`：到期判定、下次执行时间计算、描述生成。
- `AutoFlow.Core/Scheduling/ScheduleEngine.cs`：内部调度引擎（Timer 轮询、触发、自动禁用 Once）。
- `AutoFlow.Storage/Scheduling/JsonScheduleRepository.cs`：JSON 持久化调度仓库。
- `AutoFlow.Windows/Scheduling/CurrentUserStartupService.cs`：当前用户登录启动项封装。
- `AutoFlow.App/Settings/`：设置页面、配置校验和失败回滚。
- `AutoFlow.App/Tray/`：NotifyIcon 托盘及菜单状态。
- `AutoFlow.App/WindowClosePolicy.cs`：关闭、隐藏和显式退出策略。
- `AutoFlow.Tests/CurrentUserStartupServiceTests.cs`、`SettingsPageViewModelTests.cs`、`TrayMenuStateTests.cs`、`WindowClosePolicyTests.cs`：11A 自动测试。
- `docs/design/2026-07-21-产品化11A-design.md` 与 `docs/plans/2026-07-21-产品化11A.md`：11A 设计和实施记录。
- `AutoFlow.Core/HotKeys/`、`AutoFlow.Windows/HotKeys/`、`AutoFlow.App/HotKeys/`：快捷键模型、系统注册和 App 路由。
- `AutoFlow.Core/Execution/Preflight/`：统一执行前预检。
- `AutoFlow.App/Notifications/`：统一错误映射、对话框和托盘通知。
- `docs/design/2026-07-21-产品化11B-design.md` 与 `docs/plans/2026-07-21-产品化11B.md`：11B 设计和实施记录。
- `AutoFlow.Storage/Paths/`、`Backup/`、`Recovery/`：统一数据路径、升级/手动备份和异常会话标记。
- `AutoFlow.Core/Product/` 与 `AutoFlow.Infrastructure/Product/`：发布策略和产品诊断信息。
- `AutoFlow.App/Release/` 与 `scripts/`：发布冒烟入口、发布打包和稳定性监控脚本。
- `docs/design/2026-07-22-产品化11C-design.md` 与 `docs/plans/2026-07-22-产品化11C.md`：11C 设计和实施记录。
- `AutoFlow.App/Scheduling/ScheduleRunnerService.cs`：App 层调度执行服务（冲突协调）。
- `AutoFlow.App/Scheduling/SchedulePageViewModel.cs`：定时任务页面 ViewModel。
- `AutoFlow.App/Scheduling/ScheduleListItemViewModel.cs`：调度列表项 ViewModel。
- `AutoFlow.App/Scheduling/SchedulePageView.xaml(.cs)`：定时任务页面视图。
- `AutoFlow.App/Scheduling/ScheduleEditDialog.xaml(.cs)`：新建/编辑调度对话框。
- `AutoFlow.Tests/ScheduleConfigurationTests.cs`：调度配置模型测试。
- `AutoFlow.Tests/JsonScheduleRepositoryTests.cs`：调度仓库测试。
- `AutoFlow.Tests/ScheduleCalculatorTests.cs`：到期判定测试。
- `AutoFlow.Tests/ScheduleEngineTests.cs`：调度引擎测试。
- `docs/design/2026-07-20-定时任务-design.md`：Milestone 10 设计文档。
- `docs/plans/2026-07-20-定时任务.md`：Milestone 10 实施计划。

### 修改文件

- `AutoFlow.App/MainWindow.xaml`：新增定时任务页面视图引用。
- `AutoFlow.App/MainWindow.xaml.cs`：创建调度仓库、引擎、RunnerService，启动引擎。
- `AutoFlow.App/ViewModels/MainViewModel.cs`：新增 `ScheduleWorkspace`、`IsScheduleVisible` 属性和导航刷新。
- `AutoFlow.App/App.xaml.cs`：新增 `--autostart` 参数检测。
- `AutoFlow.Infrastructure/Localization/Resources/Strings.zh-CN.resx`：新增定时任务相关中文资源。
- `AutoFlow.Infrastructure/Localization/Resources/Strings.resx`：新增定时任务相关默认资源。
- `开发进度.md`：更新 Milestone 10 实现状态。
- `AutoFlow.App/App.xaml.cs`、`MainWindow.xaml.cs` 与设置页：接入统一路径、升级备份、异常恢复和产品诊断操作。
- `AutoFlow.Storage/Configuration/JsonConfigurationService.cs`、`Presets/JsonPresetRepository.cs` 与 `Scheduling/JsonScheduleRepository.cs`：接入 Schema、迁移持久化和损坏隔离。
- `Directory.Build.props` 与 `.gitignore`：固定 1.0.0 版本并排除发布产物。
- `开发进度.md`：更新至 Milestone 11C 验收完成状态。

## 5. 关键技术决策

- 内部调度器处理所有运行时调度逻辑（每天/每周/指定日期/固定间隔）；用户登录启动使用当前用户注册表启动项，不依赖 Windows Task Scheduler 或管理员权限。
- `ScheduleEngine` 使用 `System.Threading.Timer` 每 30 秒轮询一次，通过 `IScheduleRepository` 读取调度列表并检查到期。
- 到期判定窗口设为 90 秒（覆盖 30 秒轮询间隔），避免因轮询时序错过执行窗口。
- `ScheduleCalculator` 使用本地时区比较（`DateTimeOffset.ToLocalTime()`）进行 Daily/Weekly 到期判定。
- `Once` 类型执行后自动禁用（`IsEnabled = false`），其他类型只更新 `LastRunAtUtc`。
- 调度冲突通过 `IScheduleRunner` 回调到 App 层，由 `ScheduleRunnerService` 弹窗让用户选择（停止当前或跳过），弹窗不自动超时。
- 调度配置持久化到 `Config/schedules.json`（与 `appsettings.json` 同级），程序目录不可写时降级到 `%LocalAppData%/AutoFlow/Config/`。
- `CurrentUserStartupService` 写入带 `--autostart` 参数的当前可执行文件路径；实际注册状态不在 JSON 中重复保存。
- 未采用 Quartz.NET 或 Hangfire 等第三方调度库，保持零外部业务依赖。
- 全局快捷键使用 `RegisterHotKey` 和稳定命令 ID；保存采用“注册候选集合 → 保存配置”的事务，任一步失败均恢复旧集合。
- 快捷键捕获 Hook 仅在设置输入框聚焦期间存在，检测一组组合后立即结束，不抑制、不存储也不记录其他输入。
- 预检将目标窗口缺失视为警告并继续进入既有等待恢复流程；无效预设、显示器缺失、权限边界和活动执行为阻断项。
- 数据模式在启动时只解析一次：程序目录可写时使用便携模式，否则整套数据回退到 `%LocalAppData%\AutoFlow`，不混用根目录。
- 升级迁移先创建 Config/Presets 一致快照和 manifest；高版本 Schema 拒绝加载且不改写原文件。
- Release 仅支持 win-x64 self-contained 多文件绿色 ZIP；当前不加入安装器、自动更新、联网、遥测或代码签名。

## 6. 未完成事项

### P0：规划下一里程碑

Milestone 11 已完成。下一项产品目标尚未确定；继续开发前应先与用户确认范围，提交设计方案并等待确认，再编写实施计划和代码。

## 7. 当前问题和风险

- **输入框清空按钮在部分 Windows 主题下可能仍存在。** 当前通过增加 Padding 缓解，但不同 Windows 版本/主题表现可能不同。
- **调度配置不包含预设快照。** 如果预设被删除或重命名，调度仍引用旧的 `PresetId`，执行时会静默失败（`preset is null` → 返回 false）。
- **登录启动依赖可执行文件路径。** 移动绿色版目录后，设置页会将旧路径视为未注册，用户重新开启即可覆盖为新路径。
- **Windows 不能可靠返回全局快捷键的占用程序名称。** 当前可准确提示组合被其他应用占用并恢复旧配置，但不能展示占用者。
- **活动主日志使用缓冲写入。** 运行中直接读取 `.log`/`.jsonl` 可能暂时看到尚未刷新的半行；正常退出会完整刷新，不影响执行结果和会话日志。
- Git 命令会出现 `unable to access C:\Users\a1880/.config/git/ignore: Permission denied`，目前不影响仓库状态、提交或测试。
- Git 会显示 LF/CRLF 转换警告，目前不影响编译；不要为此做无关的全仓库换行重写。

## 8. 环境与依赖

- 操作系统：Windows 11 Pro；需要可交互桌面会话，GDI 截图和全局 Hook 不适用于无桌面服务会话。
- .NET SDK：实际检测为 `10.0.302`。
- 目标框架：Core/Storage/Infrastructure/Windows 为 `net10.0`；App/Tests 为 `net10.0-windows`。
- UI：WPF，`UseWPF=true`，Per-Monitor V2 DPI，应用清单为 `asInvoker`、`uiAccess=false`。
- 测试框架：MSTest `4.0.2`。
- 外部依赖：无数据库、无网络 API、无外部服务；没有业务运行所需环境变量。
- 原生依赖：Windows `user32.dll`、`gdi32.dll`、`kernel32.dll`、`advapi32.dll`、`shcore.dll`。
- 登录启动：当前用户注册表 `HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Run`，不需要管理员权限。
- 本地运行配置（被 `.gitignore` 排除）：`AutoFlow.App/bin/Debug/net10.0-windows/Config/appsettings.json`、`schedules.json`。
- 当前配置：语言 `zh-CN`；关闭行为 `Exit`；录制倒计时 0 秒；默认录制模式 `KeyPositions`；精度 `Standard`；日志保留 30 天；每预设最多 100 张失败截图。
- 默认数据根目录：程序目录可写时为可执行文件目录；否则为 `%LocalAppData%/AutoFlow/`。Config、Presets、Logs、Executions 与 Backups 始终同根。
- 默认执行日志：数据根目录下的 `Logs/Executions/`。
- 默认调度配置：`AutoFlow.App/bin/Debug/net10.0-windows/Config/schedules.json`。
- 不应提交：`bin/`、`obj/`、`.vs/`、运行配置、日志、截图、临时文件、密钥或用户录制内容。

## 9. 启动、构建与测试命令

在仓库根目录 `E:\编程\连点器_GPT` 使用 PowerShell：

```powershell
dotnet restore
```

预期：NuGet 恢复成功。当前唯一显式包依赖是 MSTest 4.0.2。

```powershell
dotnet format AutoFlow.sln --no-restore
dotnet build AutoFlow.sln --no-restore --maxcpucount:1
dotnet test AutoFlow.sln --no-build --no-restore --maxcpucount:1
```

最近结果：格式化成功；构建 0 警告、0 错误；270/270 测试通过。使用 `--maxcpucount:1` 是因为此前并行 MSBuild 曾偶发子节点崩溃，单节点稳定。

```powershell
dotnet run --project AutoFlow.App --no-build
```

预期：启动主 WPF 应用。手动验收日志目录：

```text
E:\编程\连点器_GPT\AutoFlow.App\bin\Debug\net10.0-windows\Logs\Executions
```

调度配置目录：

```text
E:\编程\连点器_GPT\AutoFlow.App\bin\Debug\net10.0-windows\Config\schedules.json
```

可选诊断入口：

```powershell
dotnet run --project AutoFlow.App -- --input-test
dotnet run --project AutoFlow.App -- --execution-test
dotnet run --project AutoFlow.App -- --editor-test
dotnet run --project AutoFlow.App -- --recording-test
dotnet run --project AutoFlow.App -- --autostart
```

最近完整自动验证：格式化成功；单节点构建 0 警告、0 错误；270/270 测试通过，其中包含统一路径、Schema 迁移、升级/手动备份、产品诊断、异常会话和发布策略测试。

## 10. 下一步建议

1. 先阅读本文件、`AGENTS.md`、`CLAUDE.md`、`开发进度.md` 和 Milestone 11C 的设计/计划文档。
2. 运行 `git status --short`、`git diff --check` 与 `git log -1`，核对工作区和最新提交。
3. 运行完整单节点构建和测试，确认环境仍为 0 警告且 270 项测试通过。
4. 核对 `scripts/Publish-Release.ps1` 的正式发布产物、manifest 和 SHA-256；发布产物位于被忽略的 `artifacts/release/`。
5. 与用户确认下一里程碑范围后提出设计方案；用户确认设计后再写实施计划并开始测试驱动实现。

## 11. 给下一个 Codex 的继续提示词

```text
请先完整阅读项目根目录的 CODEX_HANDOFF.md、AGENTS.md、CLAUDE.md、开发进度.md，以及 docs/design/2026-07-22-产品化11C-design.md 和 docs/plans/2026-07-22-产品化11C.md。随后实际运行 git status --short、git diff --check、git log -1，并核对代码与交接文件是否一致，不要重置、清理或覆盖任何未提交修改。

Milestone 11C 的统一数据路径、Schema 迁移与备份、产品诊断、异常恢复、绿色版发布和稳定性验证已完成并通过手动验收，最近完整构建 0 警告、0 错误，270/270 测试通过。请先核对 11C 提交与工作区，再与我确认下一里程碑范围并提出设计方案，等待确认后再编写实施计划和代码。
```

---

生成时间：2026-07-22（Milestone 11C 验收后）
当前分支：`main`
最新提交与工作区状态：以 `git log -1` 和 `git status --short` 的实时输出为准。
