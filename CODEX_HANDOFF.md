# 项目交接说明

## 1. 当前任务目标

当前正在实现 AutoFlow 的 **Milestone 9：执行日志与失败截图**。最终目标是：每次正式执行都生成独立、可追溯且不包含用户输入内容的任务/动作/暂停/目标等待日志；动作经过失败策略后仍失败或被跳过时，自动隐藏执行浮窗、截取整个 Windows 虚拟桌面并保存 PNG；执行前按照配置清理过期日志目录和每个预设超量的旧截图。

代码与自动测试已经完成，当前停在用户手动验收门槛。尚未确认的项目包括真实执行日志内容、暂停与窗口等待事件、实际多显示器 GDI 截图、截图时浮窗隐藏与恢复。按照 `AGENTS.md` 的约定，手动测试成功后才可更新 `开发进度.md` 的验收结论并创建中文 Git 提交。

用户长期协作要求：按 `开发文档.md` 逐步开发；在根目录维护 `开发进度.md`；小功能可合并测试，高风险功能需要暂停手测；每次用户确认测试成功后更新进度并提交一次 Git；提交主题使用中文 Conventional Commit；不要创建与项目无关的独立输出文档。

## 2. 项目当前状态

项目是 .NET 10 WPF 桌面自动化工具，目前可以构建和运行。Milestone 1～8 已开发、手动验收并提交，已具备基础工程、配置、国际化、日志底座、键鼠输入、动作模型与执行引擎、动作编辑器、预设导入导出、全局录制、窗口绑定、多显示器坐标、动作坐标可视化、正式执行、目标等待恢复以及执行浮窗。

Milestone 9 已实现但尚未手动验收、尚未提交。最近一次完整验证：格式化成功；单节点构建 0 警告、0 错误；176/176 测试通过。刚才用于验收的 `AutoFlow.App` 实例已经关闭。

- 当前分支：`main`
- 当前提交：`1045c6389ddd591f505a0f07cd9cdee721db5133`
- 最新提交：`1045c63 feat(execution): 完善正式执行与窗口目标等待`
- 工作区：存在 Milestone 9 和本交接文件的未提交修改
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

### 当前未提交但已实现的 Milestone 9

- Core 新增结构化执行事件：任务开始/完成/停止/失败，动作开始/成功/重试/跳过/失败，用户暂停/恢复，目标等待/恢复。
- 执行观察器或失败制品服务异常会降级到基础日志，不改变原任务结果。
- 每次执行创建 `Logs/Executions/{预设名}_{预设ID}/{时间}_{执行ID}/`，异步写入 `task.log` 与 `execution.jsonl`，结束时原子写入 `execution.json` 摘要。
- 日志事件不携带文本输入内容、真实按键或坐标；测试明确验证敏感文本不会写入文件。
- 最终失败与跳过失败都会请求截图，文件名为 `Screenshots/action_003_failed.png`；重复编号自动增加后缀。
- Windows 层使用 GDI `BitBlt` 捕获完整虚拟桌面的 BGRA 像素，App 层使用 WPF `PngBitmapEncoder` 写 PNG。
- 截图前临时隐藏执行浮窗，完成或异常后恢复；截图失败只记录警告。
- 执行前按 `RetentionDays` 删除过期执行目录，并按 `MaximumFailureScreenshotsPerPreset` 删除每个预设最旧的超量截图。

## 4. 文件变更说明

当前没有删除文件。以下为重要的未提交变更。

### 新增文件

- `AutoFlow.Core/Execution/ExecutionEvent.cs`：执行事件类型和不含输入载荷的事件模型。
- `AutoFlow.Core/Execution/IExecutionObserver.cs`：非阻塞事件观察契约及空实现。
- `AutoFlow.Core/Execution/IExecutionFailureArtifactService.cs`：最终失败制品上下文、截图契约及空实现。
- `AutoFlow.Core/Displays/CapturedScreenImage.cs`：虚拟桌面 BGRA 图像模型和捕获服务契约。
- `AutoFlow.Storage/Logging/LocalExecutionLogSession.cs`：每次执行的异步日志会话、目录命名、JSONL/文本写入和摘要落盘。
- `AutoFlow.Storage/Logging/ExecutionLogSummary.cs`：任务摘要模型。
- `AutoFlow.Storage/Logging/ExecutionLogCleanupService.cs`：日志保留天数和每预设截图数量清理。
- `AutoFlow.Windows/Native/NativeBitmapInterop.cs`：GDI 位图结构。
- `AutoFlow.Windows/Displays/GdiVirtualDesktopCaptureService.cs`：通过 `CreateDIBSection`、`BitBlt` 捕获虚拟桌面。
- `AutoFlow.App/Execution/WpfPngScreenshotWriter.cs`：将 BGRA 像素编码为 PNG。
- `AutoFlow.Tests/ExecutionEventTests.cs`：重试事件、跳过截图触发、暂停时长和观察器隔离测试。
- `AutoFlow.Tests/LocalExecutionLogSessionTests.cs`：双格式日志、摘要、敏感内容排除和截图命名测试。
- `AutoFlow.Tests/ExecutionLogCleanupServiceTests.cs`：过期目录和超量截图清理测试。
- `AutoFlow.Tests/ScreenshotEncodingTests.cs`：像素校验与 PNG 文件头测试。
- `docs/design/2026-07-19-执行日志与失败截图-design.md`：Milestone 9 已确认设计。
- `docs/plans/2026-07-19-执行日志与失败截图.md`：Milestone 9 实施计划，自动实现项已勾选。
- `CODEX_HANDOFF.md`：本账号切换交接文件。

### 修改文件

- `AutoFlow.Core/Execution/AutomationExecutionEngine.cs`：发布任务、动作、暂停和目标等待事件；调用失败制品服务；隔离观察器/截图异常。
- `AutoFlow.Core/Execution/AutomationExecutionContext.cs`：允许使用外部生成的执行 ID。
- `AutoFlow.Core/Execution/ExecutionRunOptions.cs`：增加可选 `ExecutionId`，使日志目录、事件和结果使用同一 ID。
- `AutoFlow.App/Execution/WpfExecutionWorkflowService.cs`：创建/释放执行日志会话、执行清理、注入观察器、协调浮窗隐藏与截图保存。
- `AutoFlow.App/MainWindow.xaml.cs`：向执行工作流传入日志保留配置。
- `AutoFlow.App/App.xaml.cs`：把已加载的 `configuration.Logs` 传给主窗口。
- `AutoFlow.Windows/Native/NativeMethods.cs`：增加桌面 DC、DIB、BitBlt 和 GDI 资源释放 P/Invoke。
- `AutoFlow.Tests/ExecutionTargetWaitingTests.cs`：验证目标等待开始与恢复事件。
- `docs/plans/2026-07-19-窗口绑定与多显示器.md`：补记 Milestone 8 等待/恢复与收尾任务已完成。
- `开发进度.md`：将当前阶段更新为 Milestone 9，并记录 176 项测试和待手动验收状态。

`git diff --stat` 对已跟踪文件显示 10 个文件、约 365 行新增和 19 行删除；新增文件未计入该统计。Git 还会提示工作副本未来可能从 LF 转为 CRLF，这是换行提示，不是构建错误。

## 5. 关键技术决策

- 维持依赖方向 `UI -> Core services -> executors -> Windows adapters`。Core 只定义事件和截图契约，不依赖 WPF、文件系统或 Win32。
- 使用观察器发布不可变事件，而不是在执行引擎直接写文件；原因是日志 I/O 不应阻塞或污染执行状态机。
- 观察器采用同步 `Record` + Storage 内部 `Channel` 入队；调用很短，实际磁盘写入由单消费者异步顺序完成。
- 明细采用 JSON Lines，原因是进程异常时已完成行仍可解析；同时在正常结束时写独立 `execution.json` 摘要，便于快速读取任务结果。
- 不把文本内容、按键值或坐标加入事件模型，从结构上降低敏感输入泄漏风险。
- 不引入截图第三方包。Windows 层使用原生 GDI 捕获像素，WPF 层使用框架自带 PNG 编码器，避免新依赖和网络恢复风险。
- 截取整个虚拟桌面而不是单窗口，原因是失败可能发生在全局模式或目标窗口已消失；完整桌面更有诊断价值。
- 截图异常不覆盖原动作结果。浮窗恢复放在 `finally` 中，避免捕获失败后悬浮控制永久消失。
- 自动清理只遍历 `Logs/Executions` 下的预设/执行目录，并在递归删除前检查解析后的路径仍位于根目录内。
- 未采用日志浏览 UI：开发文档第 39 节明确当前实时面板不显示最近日志，Milestone 9 只要求日志、截图和清理。

## 6. 未完成事项

### P0：完成 Milestone 9 手动验收

完成标准：

1. 正常执行预设后，每次执行目录存在 `task.log`、`execution.jsonl`、`execution.json`。
2. 用户暂停/继续后存在 `UserPauseStarted`、`UserPauseEnded`，并有合理持续时间。
3. 窗口绑定时关闭并恢复目标窗口，存在 `TargetWaitStarted`、`TargetWaitEnded`。
4. 日志不包含测试输入文本、真实按键或坐标。
5. 制造一次最终动作失败或跳过后生成有效 PNG；截图中没有执行浮窗；主窗口和浮窗最终正常恢复。
6. 多显示器（如当前环境具备）截图应覆盖完整虚拟桌面，包括负坐标显示器。

### P0：验收后记录并提交

用户明确确认测试成功后：先更新 `开发进度.md`，标记 Milestone 9 完成；再运行最终 `git diff --check`、构建和测试；最后创建一个聚焦的中文提交，建议主题：`feat(logging): 完成执行日志与失败截图`。不要在手动验收前提交。

### P1：继续 Milestone 10

Milestone 9 提交后，按 `开发文档.md` 设计定时任务：每天、每周、指定日期、固定间隔、开机启动、Windows Task Scheduler 协作和当前任务冲突处理。仍需先出设计、等待确认，再实施。

## 7. 当前问题和风险

- **尚未手动验证真实 GDI 截图。** 自动测试只验证 BGRA 模型和 PNG 编码；`BitBlt` 在真实多显示器、负坐标、混合 DPI 环境中的结果待确认。
- **浮窗显隐待手测。** 代码在截图前等待 60ms 让桌面完成重绘，但实际机器是否完全排除浮窗待确认。
- **故意失败不易从普通 UI 直接创建。** 可导出一个全局屏幕鼠标预设，把 `.autoflow` 中 `monitorDeviceName` 改成不存在的名称后重新导入执行，以触发坐标解析最终失败。也可对高完整性窗口测试 `SendInput` 失败，但结果受权限环境影响。
- **清理是删除操作。** 已有单元测试和根目录边界检查，但真实历史日志清理尚未手测。默认保留 30 天、每预设 100 张失败截图。
- **日志消息仍可能包含底层异常消息。** 事件模型不包含输入载荷，当前执行器异常通常不含用户输入；如果未来执行器把输入内容写入异常消息，需要再次做脱敏审查。
- **异常退出没有完整摘要。** JSONL 已写入的行可恢复，但 `execution.json` 仅在日志会话正常释放时生成；这是当前可接受的崩溃恢复策略。
- Git 命令会出现 `unable to access C:\Users\a1880/.config/git/ignore: Permission denied`，目前不影响仓库状态、提交或测试，原因待确认。
- Git 会显示 LF/CRLF 转换警告，目前不影响编译；不要为此做无关的全仓库换行重写。
- `开发进度.md` 末尾仍有部分历史性“已知限制”文字，已更新与 Schema/正式执行直接冲突的一项；其余应在对应里程碑完成时维护。

## 8. 环境与依赖

- 操作系统：Windows 桌面环境；具体版本待确认。需要可交互桌面会话，GDI 截图和全局 Hook 不适用于无桌面服务会话。
- .NET SDK：实际检测为 `10.0.302`。
- 目标框架：Core/Storage/Infrastructure/Windows 为 `net10.0`；App/Tests 为 `net10.0-windows`。
- UI：WPF，`UseWPF=true`，Per-Monitor V2 DPI，应用清单为 `asInvoker`、`uiAccess=false`。
- 测试框架：MSTest `4.0.2`。
- 外部依赖：无数据库、无网络 API、无外部服务；没有业务运行所需环境变量。
- 原生依赖：Windows `user32.dll`、`gdi32.dll`、`kernel32.dll`、`advapi32.dll`、`shcore.dll`。
- 本地运行配置（被 `.gitignore` 排除）：`AutoFlow.App/bin/Debug/net10.0-windows/Config/appsettings.json`。
- 当前配置：语言 `zh-CN`；关闭行为 `Exit`；录制倒计时 3 秒；默认录制模式 `KeyPositions`；精度 `Standard`；日志保留 30 天；每预设最多 100 张失败截图。
- 默认执行日志：`AutoFlow.App/bin/Debug/net10.0-windows/Logs/Executions/`；若程序目录不可写则回退到 `%LocalAppData%/AutoFlow/Logs/Executions/`。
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

最近结果：格式化成功；构建 0 警告、0 错误；测试 176/176 通过。使用 `--maxcpucount:1` 是因为此前并行 MSBuild 曾偶发子节点崩溃，单节点稳定。

```powershell
dotnet run --project AutoFlow.App --no-build
```

预期：启动主 WPF 应用。手动验收日志目录：

```text
E:\编程\连点器_GPT\AutoFlow.App\bin\Debug\net10.0-windows\Logs\Executions
```

可选诊断入口：

```powershell
dotnet run --project AutoFlow.App -- --input-test
dotnet run --project AutoFlow.App -- --execution-test
dotnet run --project AutoFlow.App -- --editor-test
dotnet run --project AutoFlow.App -- --recording-test
```

最近分项自动验证：Core 执行事件相关 18/18；执行日志与事件 6/6；日志清理与会话 4/4；截图编码 2/2。最终完整测试已包含这些测试，总数 176。

## 10. 下一步建议

1. 先阅读本文件、`AGENTS.md`、`CLAUDE.md`、`开发进度.md` 和 Milestone 9 的设计/计划文档。
2. 运行 `git status --short` 与 `git diff --check`，确认未提交文件仍与本交接说明一致；不要重置或覆盖工作区。
3. 运行完整单节点构建和测试，确认换账号后环境仍为 0 警告、176 项通过。
4. 启动应用，完成第 6 节 P0 手动验收。当前测试实例已关闭，需要重新启动。
5. 若测试发现问题，先修复并重新自动验证，再请用户复测高风险项。
6. 用户明确确认成功后，更新 `开发进度.md`，创建中文 Git 提交，并确认工作区干净。
7. 然后进入 Milestone 10 设计确认，不要直接开始定时任务代码。

## 11. 给下一个 Codex 的继续提示词

```text
请先完整阅读项目根目录的 CODEX_HANDOFF.md、AGENTS.md、CLAUDE.md、开发进度.md，以及 docs/design/2026-07-19-执行日志与失败截图-design.md 和 docs/plans/2026-07-19-执行日志与失败截图.md。随后实际运行 git status --short、git diff --check、git log -1，并核对代码与交接文件是否一致，不要重置、清理或覆盖任何未提交修改。

当前 Milestone 9 的执行日志、失败截图和自动清理代码已完成，完整构建 0 警告、0 错误，176/176 测试通过，但真实 GDI 截图、浮窗隐藏恢复、暂停日志和目标等待日志仍需用户手动验收。请先重新运行单节点构建与测试，然后启动 AutoFlow，指导我完成集中手测。只有在我明确回复测试成功后，才能更新开发进度.md 并创建中文 Conventional Commit，建议提交主题为 feat(logging): 完成执行日志与失败截图。提交完成后再为 Milestone 10 定时任务提出设计方案并等待确认。
```

---

生成时间：2026-07-19T05:59:18+08:00  
当前分支：`main`  
当前提交：`1045c6389ddd591f505a0f07cd9cdee721db5133`  
工作区是否存在未提交修改：**是**（Milestone 9 实现、设计/计划/进度文档以及本交接文件均未提交）
