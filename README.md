# AutoFlow

Windows 桌面自动化工具，支持录制和编辑鼠标、键盘操作，可定时执行预设任务。

## 功能

- **预设管理** — 创建、编辑、导入、导出、运行、删除自动化预设
- **动作编辑器** — 支持鼠标点击/移动/拖拽、键盘按键、文本输入、延时、动作分组（含循环）
- **录制** — 录制鼠标和键盘操作，自动生成动作序列
- **目标窗口绑定** — 将预设绑定到指定窗口，支持进程名、窗口类名、标题匹配
- **定时任务** — 为预设设置定时执行计划
- **执行日志** — 记录每次执行的结果、耗时、失败截图
- **全局快捷键** — 自定义开始/暂停/恢复/停止任务、开始/停止录制的快捷键
- **系统托盘** — 关闭窗口时可最小化到托盘，托盘菜单支持执行控制
- **多语言** — 支持中文、英文界面切换
- **管理员模式** — 可选以管理员权限启动，操作高权限窗口

## 技术栈

- .NET 10.0 / WPF
- MVVM 架构
- Windows 11 Fluent Design 风格

## 项目结构

```
AutoFlow.App            # WPF 应用层（视图、视图模型、交互逻辑）
AutoFlow.Core           # 核心领域模型（自动化动作、执行引擎、配置、日志接口）
AutoFlow.Windows        # Windows 平台层（Win32 API、输入注入、窗口枚举）
AutoFlow.Storage        # 持久化层（JSON 配置、预设存储、日志存储）
AutoFlow.Infrastructure # 基础设施（产品信息、数据备份）
AutoFlow.Tests          # 单元测试
```

## 常用命令

### 还原依赖

```bash
dotnet restore AutoFlow.sln
```

### 构建

```bash
# Debug 构建
dotnet build AutoFlow.sln

# Release 构建
dotnet build AutoFlow.sln -c Release
```

### 运行

```bash
dotnet run --project AutoFlow.App
```

以管理员权限运行（操作高权限窗口时需要）：

```powershell
Start-Process -FilePath "dotnet" -ArgumentList "run --project AutoFlow.App" -Verb RunAs
```

### 测试

```bash
dotnet test AutoFlow.sln
```

### 格式检查

```bash
dotnet format AutoFlow.sln --verify-no-changes
```

### 打包绿色版本（发布）

使用内置 PowerShell 脚本一键打包：

```powershell
.\scripts\Publish-Release.ps1 -AllowDirty
```

打包流程自动执行：
1. 还原依赖（含 win-x64 运行时）
2. 格式检查
3. Release 构建
4. 运行测试
5. 发布 self-contained 应用
6. 复制使用说明
7. 运行冒烟测试
8. 生成 manifest.json 和 checksums.sha256
9. 压缩为 zip 包

输出目录：`artifacts/release/AutoFlow-1.0.0-win-x64.zip`

参数说明：
- `-AllowDirty` — 允许 Git 工作区有未提交的修改（正式发布时不使用）
- 不加 `-AllowDirty` 时要求工作区干净

## 配置文件

程序运行后在以下目录生成配置和数据：

- **便携模式**：程序所在目录下的 `data` 文件夹
- **本地用户模式**：`%AppData%\AutoFlow` 文件夹

包含：
- `config.json` — 应用配置（语言、快捷键、录制参数、窗口状态等）
- `presets/` — 预设文件（`.autoflow` 格式）
- `schedules/` — 定时任务配置
- `logs/` — 执行日志

## 许可证

未指定。
