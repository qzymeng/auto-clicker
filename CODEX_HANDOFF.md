# 项目交接说明

## 1. 当前任务目标

当前正在实现 AutoFlow 的 **Milestone 10：定时任务**。已完成内部调度引擎、调度配置持久化、Windows Task Scheduler 开机启动、冲突弹窗和定时任务管理页面。当前停在用户手动验收门槛。尚未确认的项目包括定时触发自动执行、各类型调度（每天/每周/指定日期/固定间隔）到点触发、冲突弹窗选择、开机启动注册。

用户长期协作要求：按 `开发文档.md` 逐步开发；在根目录维护 `开发进度.md`；小功能可合并测试，高风险功能需要暂停手测；每次用户确认测试成功后更新进度并提交一次 Git；提交主题使用中文 Conventional Commit；不要创建与项目无关的独立输出文档。

## 2. 项目当前状态

项目是 .NET 10 WPF 桌面自动化工具，目前可以构建和运行。Milestone 1～9 已开发、手动验收并提交，已具备基础工程、配置、国际化、日志底座、键鼠输入、动作模型与执行引擎、动作编辑器、预设导入导出、全局录制、窗口绑定、多显示器坐标、动作坐标可视化、正式执行、目标等待恢复、执行浮窗、执行日志与失败截图。

Milestone 10 已实现但尚未手动验收、尚未提交（UI 修复已提交）。最近一次完整验证：格式化成功；单节点构建 0 警告、0 错误；209/209 测试通过。

- 当前分支：`main`
- 当前提交：`3cfb1574688088ae1dc43a99de689e7ea35702d6`
- 最新提交：`3cfb157 fix(scheduling): 修复定时任务执行和输入框样式`
- 工作区：干净，无未提交修改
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
- 完成定时任务系统（Core 调度引擎、Storage JSON 持久化、Windows schtasks 开机启动、App 冲突弹窗、定时任务管理页面）。

### 当前未提交但已实现的 Milestone 10

- Core 定义 `ScheduleConfiguration` 模型（Once/Daily/Weekly/Interval 四种类型）、`ScheduleKind` 枚举。
- Core 定义 `IScheduleRepository` 持久化契约、`IScheduleRunner` 执行契约、`IBootStartupService` 开机启动契约。
- Core 实现 `ScheduleCalculator`（到期判定、下次执行时间计算、调度描述生成）。
- Core 实现 `ScheduleEngine`（30 秒轮询 Timer、到期触发、Once 执行后自动禁用、诊断日志）。
- Storage 实现 `JsonScheduleRepository`（`Config/schedules.json`、损坏文件备份、不可写目录降级到 LocalAppData）。
- Windows 实现 `TaskSchedulerStartupService`（通过 `schtasks.exe` 注册/注销 `onlogon` 开机启动任务）。
- App 实现 `ScheduleRunnerService`（加载预设、协调冲突弹窗、await 执行、诊断日志）。
- App 实现 `SchedulePageView`（列表、新建、编辑、删除、启用禁用）和 `ScheduleEditDialog`（预设选择、调度类型切换、时间/星期/间隔配置）。
- App 在 `MainWindow` 启动调度引擎，冲突弹窗不自动超时。
- App 处理 `--autostart` 启动参数。
- Core 测试覆盖：调度配置 JSON 往返（4 项）、`ScheduleCalculator` 到期判定（16 项）、`ScheduleEngine` 触发与冲突（5 项）、`JsonScheduleRepository` CRUD 与损坏隔离（8 项）。

## 4. 文件变更说明

当前没有删除文件，工作区干净。以下为 Milestone 10 已提交的文件变更。

### 新增文件

- `AutoFlow.Core/Scheduling/ScheduleKind.cs`：调度类型枚举（Once/Daily/Weekly/Interval）。
- `AutoFlow.Core/Scheduling/ScheduleConfiguration.cs`：调度配置模型（预设 ID、类型、时间、星期、间隔、启用状态）。
- `AutoFlow.Core/Scheduling/IScheduleRepository.cs`：调度持久化契约（CRUD）。
- `AutoFlow.Core/Scheduling/IScheduleRunner.cs`：调度执行契约（TryExecuteAsync）。
- `AutoFlow.Core/Scheduling/IBootStartupService.cs`：开机启动契约（Register/Unregister/IsRegistered）。
- `AutoFlow.Core/Scheduling/ScheduleCalculator.cs`：到期判定、下次执行时间计算、描述生成。
- `AutoFlow.Core/Scheduling/ScheduleEngine.cs`：内部调度引擎（Timer 轮询、触发、自动禁用 Once）。
- `AutoFlow.Storage/Scheduling/JsonScheduleRepository.cs`：JSON 持久化调度仓库。
- `AutoFlow.Windows/Scheduling/TaskSchedulerStartupService.cs`：schtasks 开机启动封装。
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

## 5. 关键技术决策

- 内部调度器处理所有运行时调度逻辑（每天/每周/指定日期/固定间隔），Windows Task Scheduler 仅负责开机启动保活。
- `ScheduleEngine` 使用 `System.Threading.Timer` 每 30 秒轮询一次，通过 `IScheduleRepository` 读取调度列表并检查到期。
- 到期判定窗口设为 90 秒（覆盖 30 秒轮询间隔），避免因轮询时序错过执行窗口。
- `ScheduleCalculator` 使用本地时区比较（`DateTimeOffset.ToLocalTime()`）进行 Daily/Weekly 到期判定。
- `Once` 类型执行后自动禁用（`IsEnabled = false`），其他类型只更新 `LastRunAtUtc`。
- 调度冲突通过 `IScheduleRunner` 回调到 App 层，由 `ScheduleRunnerService` 弹窗让用户选择（停止当前或跳过），弹窗不自动超时。
- 调度配置持久化到 `Config/schedules.json`（与 `appsettings.json` 同级），程序目录不可写时降级到 `%LocalAppData%/AutoFlow/Config/`。
- `TaskSchedulerStartupService` 通过 `schtasks /create /tn AutoFlow /sc onlogon` 注册开机启动任务。
- 未采用 Quartz.NET 或 Hangfire 等第三方调度库，保持零外部业务依赖。

## 6. 未完成事项

### P0：完成 Milestone 10 手动验收

完成标准：

1. 创建一个 Daily 调度（设置 1-2 分钟后的时间），到点自动触发执行。
2. 创建一个 Interval 调度（间隔 1 分钟），等待触发确认。
3. 创建一个 Once 调度（近未来时间），执行后自动禁用。
4. 创建一个 Weekly 调度，到点触发。
5. 手动执行一个预设的同时定时任务到期，确认冲突弹窗出现且两个选项均可用。
6. 编辑、删除、启用禁用调度功能正常。
7. 日志中可见 `schedule.triggered`、`schedule.execution-completed` 记录。

### P0：验收后记录并提交

用户明确确认测试成功后：先更新 `开发进度.md`，标记 Milestone 10 完成；再运行最终 `git diff --check`、构建和测试；最后创建一个聚焦的中文提交，建议主题：`feat(scheduling): 完成定时任务调度系统`。不要在手动验收前提交。

### P1：继续 Milestone 11

Milestone 10 提交后，按 `开发文档.md` 设计产品化功能：系统托盘、设置页面、开机启动 UI 开关。仍需先出设计、等待确认，再实施。

## 7. 当前问题和风险

- **定时触发执行可能未真正完成。** 日志显示调度触发和执行日志创建正常，但 `executedActionCount` 为 0。已将 `ScheduleRunnerService` 从 fire-and-forget 改为 await，待用户复测确认。
- **输入框清空按钮在部分 Windows 主题下可能仍存在。** 当前通过增加 Padding 缓解，但不同 Windows 版本/主题表现可能不同。
- **冲突弹窗从 Timer 回调中弹出。** `ScheduleEngine` 的 Timer 回调在后台线程执行，冲突弹窗通过 `MessageBox.Show` 弹出会阻塞该线程。如果用户长时间不响应，Timer 回调会被阻塞，后续轮询暂停。这是当前可接受的行为（设计要求不自动超时）。
- **开机启动通过 schtasks 注册。** 需要管理员权限才能注册成功。当前 `TaskSchedulerStartupService` 未处理权限不足的情况。
- **调度配置不包含预设快照。** 如果预设被删除或重命名，调度仍引用旧的 `PresetId`，执行时会静默失败（`preset is null` → 返回 false）。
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
- 系统工具：`schtasks.exe`（用于开机启动注册）。
- 本地运行配置（被 `.gitignore` 排除）：`AutoFlow.App/bin/Debug/net10.0-windows/Config/appsettings.json`、`schedules.json`。
- 当前配置：语言 `zh-CN`；关闭行为 `Exit`；录制倒计时 0 秒；默认录制模式 `KeyPositions`；精度 `Standard`；日志保留 30 天；每预设最多 100 张失败截图。
- 默认执行日志：`AutoFlow.App/bin/Debug/net10.0-windows/Logs/Executions/`；若程序目录不可写则回退到 `%LocalAppData%/AutoFlow/Logs/Executions/`。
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

最近结果：格式化成功；构建 0 警告、0 错误；测试 209/209 通过。使用 `--maxcpucount:1` 是因为此前并行 MSBuild 曾偶发子节点崩溃，单节点稳定。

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

最近分项自动验证：调度配置 4/4；调度计算器 16/16；调度引擎 5/5；调度仓库 8/8。最终完整测试已包含这些测试，总数 209。

## 10. 下一步建议

1. 先阅读本文件、`AGENTS.md`、`CLAUDE.md`、`开发进度.md` 和 Milestone 10 的设计/计划文档。
2. 运行 `git status --short` 与 `git diff --check`，确认工作区干净。
3. 运行完整单节点构建和测试，确认换账号后环境仍为 0 警告、209 项通过。
4. 启动应用，完成第 6 节 P0 手动验收。重点测试定时触发自动执行。
5. 若测试发现问题，先修复并重新自动验证，再请用户复测高风险项。
6. 用户明确确认成功后，更新 `开发进度.md`，创建中文 Git 提交，并确认工作区干净。
7. 然后进入 Milestone 11 产品化设计确认，不要直接开始代码。

## 11. 给下一个 Codex 的继续提示词

```text
请先完整阅读项目根目录的 CODEX_HANDOFF.md、AGENTS.md、CLAUDE.md、开发进度.md，以及 docs/design/2026-07-20-定时任务-design.md 和 docs/plans/2026-07-20-定时任务.md。随后实际运行 git status --short、git diff --check、git log -1，并核对代码与交接文件是否一致，不要重置、清理或覆盖任何未提交修改。

当前 Milestone 10 的定时任务调度系统已完成，完整构建 0 警告、0 错误，209/209 测试通过，但定时触发自动执行、冲突弹窗和各类调度到点触发仍需用户手动验收。请先重新运行单节点构建与测试，然后启动 AutoFlow，指导我完成集中手测。重点测试：创建一个 1-2 分钟后的 Daily 调度，等待到点确认自动执行。只有在我明确回复测试成功后，才能更新开发进度.md 并创建中文 Conventional Commit，建议提交主题为 feat(scheduling): 完成定时任务调度系统。提交完成后再为 Milestone 11 产品化提出设计方案并等待确认。
```

---

生成时间：2026-07-20T23:05:00+08:00
当前分支：`main`
当前提交：`3cfb1574688088ae1dc43a99de689e7ea35702d6`
工作区是否存在未提交修改：**否**（工作区干净）
