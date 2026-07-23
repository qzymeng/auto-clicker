# 项目交接说明

## 1. 当前任务目标

AutoFlow 已完成 Milestone 1～11C。本次对话的目标是生成供切换 Codex 账号使用的完整账号交接文件；本次只更新 CODEX_HANDOFF.md，不修改业务代码、不重置或清理工作区。

产品预期结果：Windows 用户可运行 AutoFlow，编辑和执行自动化预设，使用全局快捷键、托盘、登录启动和定时任务，并通过绿色版目录提供统一数据路径、配置迁移/备份、诊断、异常恢复和可验证的发布包。下一里程碑范围待用户确认。

## 2. 项目当前状态

- 项目可构建、可测试，并已完成正式 Release 发布脚本验证。
- 当前分支：main。
- 最新提交：a676630bce77cd1049401ecf4b4bc59ff5bbd777。
- 最新提交主题：feat(product): 完成绿色版发布与稳定性验证。
- 本次检查时工作区在更新本文件前是干净的；更新本文件后预期只有 CODEX_HANDOFF.md 自身出现未提交修改。
- 仓库没有 README；项目事实以 开发文档.md、AGENTS.md、CLAUDE.md、开发进度.md、docs/design/ 和 docs/plans/ 为准。
- 最近完整自动验证：dotnet format 通过；单节点构建 0 警告、0 错误；270/270 测试通过。
- 正式包：artifacts/release/AutoFlow-1.0.0-win-x64.zip。
- 正式 manifest：版本 1.0.0，运行时 win-x64，self-contained，dirty=false，提交 a676630，478 个文件。
- ZIP SHA-256：d648485ef5c74c17fede72fe64e6c7a9ac246d6bdf3759c3414f70059d1d7267。

## 3. 已完成的工作

### 基础工程与执行

- 建立 AutoFlow.Core、AutoFlow.App、AutoFlow.Windows、AutoFlow.Storage、AutoFlow.Infrastructure、AutoFlow.Tests 分层的 .NET 10 WPF 解决方案。
- 完成配置、本地化、异步双格式日志、键鼠输入、动作模型、等待/循环/失败策略、暂停/继续/单步/停止。
- 完成预设编辑、Schema 1→4 迁移、导入导出、全局/窗口存在/窗口绑定目标、多显示器客户区坐标。
- 完成全局录制、权限边界、录制浮窗、动作坐标可视化、正式执行、目标缺失等待恢复、执行浮窗、动作路径避让、执行日志、失败截图和清理。

### Milestone 10：定时任务

- Core 提供 Once、Daily、Weekly、Interval 模型、计算器、30 秒轮询引擎和执行契约。
- Storage 提供 JSON 调度仓库、损坏隔离；App 提供调度页面、编辑对话框、执行记录和冲突弹窗。
- 登录启动使用当前用户 HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Run，不要求管理员权限。
- 已修复后台 Timer 访问 WPF、编辑时间后历史未清理、固定间隔首次触发、轮询重入和重复执行等问题。
- 用户确认 Daily 到点执行、编辑时间后再次执行和界面执行记录。

### Milestone 11A/11B

- 11A：设置页、关闭行为、系统托盘、托盘任务控制、当前用户登录启动和 --autostart 隐藏启动。
- 11B：七项全局快捷键、重复和外部冲突检测、事务回滚、统一执行前预检、错误对话框、后台托盘通知。
- 用户已确认 11A/11B 的持久化、托盘、登录启动、快捷键、录制、坐标确认、预检和错误展示。

### Milestone 11C：产品化

- 启动时一次解析统一数据根目录：程序目录可写时便携，否则整体回退到 %LocalAppData%\\AutoFlow；Config、Presets、Logs、Executions、Backups 不混用。
- 配置和调度加入 Schema 2、高版本拒绝、原子迁移和损坏隔离；预设内部迁移会持久化。
- 升级前备份 Config/Presets 和 manifest，保留最近三份；手动 ZIP 排除日志和临时文件。
- 设置页显示版本、运行时、系统、架构、数据模式和路径，支持复制诊断、打开目录和创建备份。
- 会话标记和全局异常边界支持一次性恢复提示，不补跑任务；正常退出清理标记。
- 发布脚本生成 win-x64 self-contained 多文件 ZIP、manifest、SHA-256，并执行 Release 构建、测试和冒烟；版本固定 1.0.0。
- 用户完成 11C-A 至 11C-E：绿色版非 ASCII 路径、诊断、迁移/备份、损坏隔离、异常恢复和只读回退。
- 11C-F 按用户明确要求未等待 8 小时，实际运行约 3 小时 40 分钟；应用始终响应，169 次调度完成，错误/异常为 0，正常退出后日志刷新和会话标记清理。不能将其描述为完成 8 小时验证。

## 4. 文件变更说明

当前提交 a676630 中无已删除文件；生成物 bin、obj、artifacts 和运行配置被 .gitignore 排除。

- AutoFlow.Core/Configuration/AppConfiguration.cs、ConfigurationSchema.cs：配置 Schema 版本化。
- AutoFlow.Core/Scheduling/ScheduleSchema.cs：调度 Schema 版本化。
- AutoFlow.Core/Product/：诊断、备份契约和发布清单策略。
- AutoFlow.Storage/Paths/：统一便携/本机用户数据路径与可写性探测。
- AutoFlow.Storage/Configuration/、Presets/、Scheduling/：迁移、高版本拒绝、原子写入、内部迁移持久化和损坏隔离。
- AutoFlow.Storage/Backup/：升级一致性备份与手动 ZIP 备份。
- AutoFlow.Storage/Recovery/ApplicationSessionMarker.cs：异常会话检测、正常退出清理和一次性恢复。
- AutoFlow.Storage/Logging/LocalFileLogger.cs：统一日志路径入口，Channel 异步缓冲写入。
- AutoFlow.App/App.xaml.cs、MainWindow.xaml.cs：路径注入、升级备份、异常边界、恢复提示和诊断操作。
- AutoFlow.App/Settings/：关于/诊断、路径、复制、打开目录和备份入口。
- AutoFlow.App/Release/ReleaseSmokeTest.cs：无界面发布冒烟入口。
- AutoFlow.Infrastructure/Product/ 与两个 Strings.resx：产品信息和本地化文案。
- Directory.Build.props：固定版本 1.0.0，Release 不输出 PDB。
- scripts/Publish-Release.ps1：正式发布；scripts/Test-ReleasePackage.ps1：发布包检查；scripts/Monitor-Stability.ps1：稳定性采样。
- packaging/使用说明.txt：绿色版使用说明。
- AutoFlow.Tests/：路径、迁移、备份、诊断、恢复、发布策略和仓库回归测试。
- docs/design/2026-07-22-产品化11C-design.md、docs/plans/2026-07-22-产品化11C.md：11C 设计和计划。
- 开发进度.md：记录至 11C 验收完成。
- CODEX_HANDOFF.md：本次账号切换交接内容。

## 5. 关键技术决策

- 依赖流保持 UI → Core 服务 → 执行器 → Windows 适配器；P/Invoke、Hook、SendInput、DPI、截图和权限边界隔离在 Windows/App。
- 使用 .NET 10 WPF、MVVM、零业务第三方依赖；测试使用 MSTest 4.0.2。
- 调度由内部 ScheduleEngine 负责，登录启动只负责保活；不使用 Quartz、Hangfire 或 Windows Task Scheduler 作为运行时调度器。
- 调度 30 秒轮询、90 秒到期补偿窗口；LastTriggeredAtUtc 防重复，长任务期间禁止重入。
- 数据根目录启动时解析一次并注入所有持久化服务，避免 Config、Presets、Logs 分裂。
- Schema 迁移使用显式版本、迁移前备份、原子替换和高版本拒绝。
- Release 为 win-x64 self-contained 多文件绿色 ZIP；不加入安装器、自动更新、联网、遥测或代码签名。
- 全局快捷键使用 RegisterHotKey 事务注册；输入捕获只在输入框聚焦时启用，不屏蔽或保存其他按键。
- 结构化日志不记录文本输入、真实按键内容或坐标内容。

## 6. 未完成事项

### P0：下一里程碑范围待确认

Milestone 11 已完成。下一产品目标尚未确定。完成标准：用户确认目标和设计方案，创建对应 docs/design/ 与 docs/plans/ 文档后再实施。

### P1：可选增强（均待确认）

- 面向用户的日志浏览界面，且不得泄露敏感输入。
- 运行时语言热切换和英文资源。
- 预设删除、搜索、排序、分类、自动保存、草稿恢复和自动备份。
- 如用户需要，再完成完整 8 小时稳定性浸泡；当前仅完成约 3 小时 40 分钟。

## 7. 当前问题和风险

- 没有 README；新账号应先阅读开发文档.md 和本文件。
- 活动主 .log/.jsonl 使用缓冲写入，运行中读取可能看到未刷新的半行；正常退出会完整刷新。若需要实时日志浏览，应增加显式刷新/轮换。
- 调度引用 PresetId 而非快照；预设不可用时应在 UI/预检中明确提示。
- Windows 可检测快捷键被占用，但不能可靠返回占用程序名称。
- 移动绿色版目录后需重新保存登录启动设置。
- 只有简体中文，语言热切换未实现。
- GDI 截图和全局 Hook 需要可交互桌面会话。
- git 可能提示用户配置目录权限和 LF/CRLF 转换警告；目前不影响构建、测试或提交。
- 11C-F 未完成完整 8 小时，这是用户明确缩短验收范围的结果。

## 8. 环境与依赖

- 当前环境：Windows build 26100；需可交互桌面。
- .NET SDK：10.0.302；验证运行时 .NET 10.0.10。
- 目标框架：Core/Storage/Infrastructure/Windows 为 net10.0；App/Tests 为 net10.0-windows。
- UI：WPF；Windows Forms 仅用于 NotifyIcon。
- 测试框架：MSTest 4.0.2。
- 数据库、外部业务服务、网络 API：无。
- 必要环境变量：无。
- 原生依赖：user32.dll、gdi32.dll、kernel32.dll、advapi32.dll、shcore.dll 等 Windows API。
- 默认数据根：程序目录可写时为可执行文件目录，否则 %LocalAppData%\\AutoFlow。
- 不得提交用户配置、日志、截图、录制内容、密码、API Key 或令牌。

## 9. 启动、构建与测试命令

项目根目录：E:\\编程\\连点器_GPT。

    dotnet restore

    dotnet format AutoFlow.sln --no-restore
    dotnet build AutoFlow.sln --no-restore --maxcpucount:1
    dotnet test AutoFlow.sln --no-build --no-restore --maxcpucount:1

预期：格式通过；构建 0 警告、0 错误；270/270 测试通过。

    dotnet run --project AutoFlow.App --no-build

可选诊断：

    dotnet run --project AutoFlow.App -- --input-test
    dotnet run --project AutoFlow.App -- --execution-test
    dotnet run --project AutoFlow.App -- --editor-test
    dotnet run --project AutoFlow.App -- --recording-test
    dotnet run --project AutoFlow.App -- --autostart

正式发布（写入被忽略的 artifacts/release/）：

    pwsh -File scripts/Publish-Release.ps1

预期：干净工作区检查、Release 构建 0 警告/0 错误、270/270 测试、冒烟通过，并生成 ZIP、manifest 和 SHA-256。

发布包检查：

    pwsh -File scripts/Test-ReleasePackage.ps1 -PackagePath artifacts/release/AutoFlow-1.0.0-win-x64

稳定性监控：

    pwsh -File scripts/Monitor-Stability.ps1 -TargetProcessId <PID> -ExpectedProcessPath <绝对路径> -OutputDirectory <输出目录>

监控默认 8 小时、30 分钟预热、按小时采样；当前 11C 不应声称完成 8 小时。

## 10. 下一步建议

1. 新账号先运行 git status --short、git diff --check、git log -1，确认只有本文件未提交修改。
2. 阅读 AGENTS.md、CLAUDE.md、开发文档.md、开发进度.md、本文件及 11C 设计/计划。
3. 如需保留本次交接信息，先提交 CODEX_HANDOFF.md；否则必须明确切换账号时会有该未提交修改。
4. 与用户确认下一里程碑范围，不要从可选增强中猜测需求。
5. 新目标先设计确认，再写计划、测试和代码；不要未经确认加入安装器、自动更新或联网。

## 11. 给下一个 Codex 的继续提示词

请先完整阅读项目根目录的 CODEX_HANDOFF.md、AGENTS.md、CLAUDE.md、开发文档.md、开发进度.md，以及 docs/design/2026-07-22-产品化11C-design.md 和 docs/plans/2026-07-22-产品化11C.md。随后实际运行 git status --short、git diff --check、git log -1，并核对代码与交接文件是否一致；不要重置、清理或覆盖任何未提交修改。

当前仓库为 main 分支，Milestone 1～11C 已完成，最新提交为 a676630 feat(product): 完成绿色版发布与稳定性验证。11C 的统一数据路径、Schema 迁移/升级备份、产品诊断、异常恢复、1.0.0 win-x64 self-contained 绿色版发布和用户手测均已完成；自动验证为 270/270 测试通过、构建 0 警告 0 错误。11C-F 按用户要求只运行约 3 小时 40 分钟，不要声称完成 8 小时浸泡。

本次账号切换只更新 CODEX_HANDOFF.md。先确认是否存在未提交的该文件修改。下一步不要猜测产品需求：先询问并确认下一里程碑范围，再按 CLAUDE.md 先设计、再计划、再 TDD 实现。不要未经确认加入安装器、自动更新、联网、遥测或代码签名。

生成时间：2026-07-22 15:03:42 +08:00
当前分支：main
当前提交：a676630bce77cd1049401ecf4b4bc59ff5bbd777
工作区状态：更新本文件后存在未提交修改，预期仅为 CODEX_HANDOFF.md。
