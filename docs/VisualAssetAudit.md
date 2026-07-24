# Actorym 轻序 — 视觉资源审计报告

**审计日期：** 2026-07-24
**审计范围：** AutoFlow.App 项目全部 XAML、C# 和资源文件
**审计目标：** 识别所有依赖系统字体、开发电脑字体或外部环境的视觉资源

---

## 一、审计摘要

| 指标 | 数量 |
|------|------|
| 总视觉资源引用 | 27 |
| 使用 Segoe Fluent Icons 的位置 | 16 |
| 使用 PNG 图片的位置 | 4 |
| 使用 ICO 图标的位置 | 3 |
| P0 风险项（方框/缺失） | 16 |
| P1 风险项（部分系统异常） | 4 |
| P2 风险项（风格不统一） | 4 |
| P3 风险项（可选优化） | 3 |

---

## 二、完整资源清单

**图标风格标注：**
- **风格A** = Fluent Regular 线性（24×24, stroke=1.5, fill=none）
- **风格B** = 像素对齐 Geometry（10×10, stroke=1, SnapsToDevicePixels）
- **风格C** = 填充图标（24×24, 实心填充, 状态色）

### 2.1 主窗口 — 标题栏

| 编号 | 页面/模块 | 控件/场景 | 当前资源 | 当前类型 | 资源位置 | Win10可靠 | Win11可靠 | 普通发布可靠 | SingleFile可靠 | 干净系统可靠 | 存在问题 | 建议风格 | 建议资源键 | 需重新生成 | 风险 |
|------|----------|----------|----------|----------|----------|-----------|-----------|-------------|---------------|-------------|----------|----------|-----------|-----------|------|
| A01 | MainWindow | 窗口图标 | app.ico | ICO | MainWindow.xaml:12 | ✅ | ✅ | ✅ | ✅ | ✅ | 无 | ICO | App.Icon | 否 | P3 |
| A02 | MainWindow | 标题栏应用图标 | pack://...app.ico | ICO→Image | MainWindow.xaml:58 | ✅ | ✅ | ✅ | ✅ | ✅ | 无 | ICO | App.Icon | 否 | P3 |
| A03 | MainWindow | 最小化按钮 | &#xE949; (Segoe Fluent Icons) | 系统字体 Glyph | MainWindow.xaml:79-82 | ❌ | ✅ | ❌ | ❌ | ❌ | Win10/干净系统显示方框 | 风格B | Icon.WindowChrome.Minimize | 是 | P0 |
| A04 | MainWindow | 最大化按钮 | &#xE739; (Segoe Fluent Icons) | 系统字体 Glyph | MainWindow.xaml:93-96 | ❌ | ✅ | ❌ | ❌ | ❌ | Win10/干净系统显示方框 | 风格B | Icon.WindowChrome.Maximize | 是 | P0 |
| A05 | MainWindow | 还原按钮 | &#xE923; (C# 动态) | 系统字体 Glyph | MainWindow.xaml.cs:341-343 | ❌ | ✅ | ❌ | ❌ | ❌ | Win10/干净系统显示方框 | 风格B | Icon.WindowChrome.Restore | 是 | P0 |
| A06 | MainWindow | 关闭按钮 | &#xE8BB; (Segoe Fluent Icons) | 系统字体 Glyph | MainWindow.xaml:106-109 | ❌ | ✅ | ❌ | ❌ | ❌ | Win10/干净系统显示方框 | 风格B | Icon.WindowChrome.Close | 是 | P0 |
| A07 | MainWindow | 导航折叠按钮 | &#xE76B; (Segoe Fluent Icons) | 系统字体 Glyph | MainWindow.xaml:136-138 | ❌ | ✅ | ❌ | ❌ | ❌ | Win10/干净系统显示方框 | 风格B | Icon.Navigation.Collapse | 是 | P0 |
| A08 | MainWindow | 导航展开(C#) | &#xE76B; (C# 动态) | 系统字体 Glyph | MainWindow.xaml.cs:360 | ❌ | ✅ | ❌ | ❌ | ❌ | Win10/干净系统显示方框 | 风格B | Icon.Navigation.Expand | 是 | P0 |
| A09 | MainWindow | 导航项图标 | {Binding Glyph} (Segoe Fluent Icons) | 系统字体 Glyph | MainWindow.xaml:157-161 | ❌ | ✅ | ❌ | ❌ | ❌ | Win10/干净系统显示方框 | 风格A | 见导航项表 | 是 | P0 |

### 2.2 导航项图标（C# 中定义）

| 编号 | 页面/模块 | 控件/场景 | 当前资源 | 当前类型 | 资源位置 | Win10可靠 | Win11可靠 | 普通发布可靠 | SingleFile可靠 | 干净系统可靠 | 存在问题 | 建议风格 | 建议资源键 | 需重新生成 | 风险 |
|------|----------|----------|----------|----------|----------|-----------|-----------|-------------|---------------|-------------|----------|----------|-----------|-----------|------|
| B01 | 导航-预设 | 导航列表项 | 未识别字符 (U+E8??) | 系统字体 Glyph | MainViewModel.cs:31 | ❌ | ✅ | ❌ | ❌ | ❌ | Win10/干净系统显示方框 | 风格A | Icon.Navigation.Presets | 是 | P0 |
| B02 | 导航-定时任务 | 导航列表项 | 未识别字符 (U+E8??) | 系统字体 Glyph | MainViewModel.cs:34 | ❌ | ✅ | ❌ | ❌ | ❌ | Win10/干净系统显示方框 | 风格A | Icon.Navigation.Schedules | 是 | P0 |
| B03 | 导航-日志 | 导航列表项 | 未识别字符 (U+E8??) | 系统字体 Glyph | MainViewModel.cs:37 | ❌ | ✅ | ❌ | ❌ | ❌ | Win10/干净系统显示方框 | 风格A | Icon.Navigation.Logs | 是 | P0 |
| B04 | 导航-设置 | 导航列表项 | 未识别字符 (U+E8??) | 系统字体 Glyph | MainViewModel.cs:40 | ❌ | ✅ | ❌ | ❌ | ❌ | Win10/干净系统显示方框 | 风格A | Icon.Navigation.Settings | 是 | P0 |

### 2.3 预设管理页

| 编号 | 页面/模块 | 控件/场景 | 当前资源 | 当前类型 | 资源位置 | Win10可靠 | Win11可靠 | 普通发布可靠 | SingleFile可靠 | 干净系统可靠 | 存在问题 | 建议风格 | 建议资源键 | 需重新生成 | 风险 |
|------|----------|----------|----------|----------|----------|-----------|-----------|-------------|---------------|-------------|----------|----------|-----------|-----------|------|
| C01 | PresetLibraryView | 新建预设按钮 | &#xE710; (Segoe Fluent Icons) | 系统字体 Glyph | PresetLibraryView.xaml:42-44 | ❌ | ✅ | ❌ | ❌ | ❌ | Win10/干净系统显示方框 | 风格A | Icon.Command.Add | 是 | P0 |
| C02 | PresetLibraryView | 导入预设按钮 | &#xE8B5; (Segoe Fluent Icons) | 系统字体 Glyph | PresetLibraryView.xaml:55-57 | ❌ | ✅ | ❌ | ❌ | ❌ | Win10/干净系统显示方框 | 风格A | Icon.Command.Import | 是 | P0 |
| C03 | PresetLibraryView | 运行预设按钮 | &#xE768; (Segoe Fluent Icons) | 系统字体 Glyph | PresetLibraryView.xaml:223-226 | ❌ | ✅ | ❌ | ❌ | ❌ | Win10/干净系统显示方框 | 风格A | Icon.Execution.Start | 是 | P0 |
| C04 | PresetLibraryView | 删除预设按钮 | &#xE74D; (Segoe Fluent Icons) | 系统字体 Glyph | PresetLibraryView.xaml:233-236 | ❌ | ✅ | ❌ | ❌ | ❌ | Win10/干净系统显示方框 | 风格A | Icon.Command.Delete | 是 | P0 |
| C05 | PresetLibraryView | 空状态插画 | empty-state.png | PNG | PresetLibraryView.xaml:78 | ✅ | ✅ | ✅ | ✅ | ✅ | 风格不统一，所有空状态共用同一张 | SVG/Illustration | Illustration.Empty.Presets | 是 | P2 |

### 2.4 动作编辑器

| 编号 | 页面/模块 | 控件/场景 | 当前资源 | 当前类型 | 资源位置 | Win10可靠 | Win11可靠 | 普通发布可靠 | SingleFile可靠 | 干净系统可靠 | 存在问题 | 建议风格 | 建议资源键 | 需重新生成 | 风险 |
|------|----------|----------|----------|----------|----------|-----------|-----------|-------------|---------------|-------------|----------|----------|-----------|-----------|------|
| D01 | ActionEditorView | 鼠标动作图标 |  (Segoe Fluent Icons) | 系统字体 Glyph | ActionEditorViewModel.cs:121 | ❌ | ✅ | ❌ | ❌ | ❌ | Win10/干净系统显示方框 | 风格A | Icon.Action.MouseMove | 是 | P0 |
| D02 | ActionEditorView | 键盘动作图标 |  (Segoe Fluent Icons) | 系统字体 Glyph | ActionEditorViewModel.cs:122 | ❌ | ✅ | ❌ | ❌ | ❌ | Win10/干净系统显示方框 | 风格A | Icon.Action.KeyboardDown | 是 | P0 |
| D03 | ActionEditorView | 文本输入图标 |  (Segoe Fluent Icons) | 系统字体 Glyph | ActionEditorViewModel.cs:123 | ❌ | ✅ | ❌ | ❌ | ❌ | Win10/干净系统显示方框 | 风格A | Icon.Action.TextInput | 是 | P0 |
| D04 | ActionEditorView | 延时动作图标 |  (Segoe Fluent Icons) | 系统字体 Glyph | ActionEditorViewModel.cs:124 | ❌ | ✅ | ❌ | ❌ | ❌ | Win10/干净系统显示方框 | 风格A | Icon.Action.Delay | 是 | P0 |
| D05 | ActionEditorView | 分组动作图标 |  (Segoe Fluent Icons) | 系统字体 Glyph | ActionEditorViewModel.cs:125 | ❌ | ✅ | ❌ | ❌ | ❌ | Win10/干净系统显示方框 | 风格A | Icon.Action.Group | 是 | P0 |
| D06 | ActionEditorView | 调色板图标显示 | {Binding Glyph} (Segoe Fluent Icons) | 系统字体 Glyph | ActionEditorView.xaml:423-425 | ❌ | ✅ | ❌ | ❌ | ❌ | Win10/干净系统显示方框 | 风格A | (同上5项) | 是 | P0 |

### 2.5 定时任务页

| 编号 | 页面/模块 | 控件/场景 | 当前资源 | 当前类型 | 资源位置 | Win10可靠 | Win11可靠 | 普通发布可靠 | SingleFile可靠 | 干净系统可靠 | 存在问题 | 建议风格 | 建议资源键 | 需重新生成 | 风险 |
|------|----------|----------|----------|----------|----------|-----------|-----------|-------------|---------------|-------------|----------|-------------|-----------|-----------|------|
| E01 | SchedulePageView | 新建任务按钮 | &#xE710; (Segoe Fluent Icons) | 系统字体 Glyph | SchedulePageView.xaml:41-43 | ❌ | ✅ | ❌ | ❌ | ❌ | Win10/干净系统显示方框 | 风格A | Icon.Command.Add | 是 | P0 |
| E02 | SchedulePageView | 空状态插画 | empty-state.png | PNG | SchedulePageView.xaml:63 | ✅ | ✅ | ✅ | ✅ | ✅ | 复用预设页同一张，语义不精确 | SVG/Illustration | Illustration.Empty.Schedules | 是 | P2 |

### 2.6 录制功能

| 编号 | 页面/模块 | 控件/场景 | 当前资源 | 当前类型 | 资源位置 | Win10可靠 | Win11可靠 | 普通发布可靠 | SingleFile可靠 | 干净系统可靠 | 存在问题 | 建议风格 | 建议资源键 | 需重新生成 | 风险 |
|------|----------|----------|----------|----------|----------|-----------|-----------|-------------|---------------|-------------|----------|-------------|-----------|-----------|------|
| F01 | RecordingStatusWindow | 录制状态图标 | &#xE700; (Segoe Fluent Icons) | 系统字体 Glyph | RecordingStatusWindow.xaml:41-44 | ❌ | ✅ | ❌ | ❌ | ❌ | Win10/干净系统显示方框 | 风格C | Icon.Recording.Start | 是 | P0 |

### 2.7 日志浏览页

| 编号 | 页面/模块 | 控件/场景 | 当前资源 | 当前类型 | 资源位置 | Win10可靠 | Win11可靠 | 普通发布可靠 | SingleFile可靠 | 干净系统可靠 | 存在问题 | 建议风格 | 建议资源键 | 需重新生成 | 风险 |
|------|----------|----------|----------|----------|----------|-----------|-----------|-------------|---------------|-------------|----------|-------------|-----------|-----------|------|
| G01 | LogBrowserView | 空状态插画 | empty-state.png | PNG | LogBrowserView.xaml:25 | ✅ | ✅ | ✅ | ✅ | ✅ | 复用同一张，语义不精确 | SVG/Illustration | Illustration.Empty.Logs | 是 | P2 |

### 2.8 设置页

| 编号 | 页面/模块 | 控件/场景 | 当前资源 | 当前类型 | 资源位置 | Win10可靠 | Win11可靠 | 普通发布可靠 | SingleFile可靠 | 干净系统可靠 | 存在问题 | 建议风格 | 建议资源键 | 需重新生成 | 风险 |
|------|----------|----------|----------|----------|----------|-----------|-----------|-------------|---------------|-------------|----------|-------------|-----------|-----------|------|
| H01 | SettingsPageView | 页面标题 | Segoe UI Variable Display | 系统字体 | SettingsPageView.xaml:20 | ⚠️ | ✅ | ⚠️ | ⚠️ | ⚠️ | Win10可能无此字体变体 | 保留（有Segoe UI回退） | — | 否 | P1 |

### 2.9 主题/全局控件

| 编号 | 页面/模块 | 控件/场景 | 当前资源 | 当前类型 | 资源位置 | Win10可靠 | Win11可靠 | 普通发布可靠 | SingleFile可靠 | 干净系统可靠 | 存在问题 | 建议风格 | 建议资源键 | 需重新生成 | 风险 |
|------|----------|----------|----------|----------|----------|-----------|-----------|-------------|---------------|-------------|----------|-------------|-----------|-----------|------|
| I01 | FluentTheme | ComboBox 下拉箭头 | &#xE70D; (Segoe Fluent Icons) | 系统字体 Glyph | FluentTheme.xaml:524-525 | ❌ | ✅ | ❌ | ❌ | ❌ | Win10/干净系统显示方框 | 风格B | Icon.Command.DropdownArrow | 是 | P0 |
| I02 | FluentTheme | CheckBox 勾选标记 | &#xE73E; (Segoe Fluent Icons) | 系统字体 Glyph | FluentTheme.xaml:658-659 | ❌ | ✅ | ❌ | ❌ | ❌ | Win10/干净系统显示方框 | 风格C | Icon.State.Success | 是 | P0 |
| I03 | FluentTheme | 窗口基础字体 | Segoe UI Variable Text, Segoe UI, Microsoft YaHei UI | 系统字体 | FluentTheme.xaml:114 | ⚠️ | ✅ | ⚠️ | ⚠️ | ⚠️ | 有回退，但变量字体可能缺失 | 保留（有回退） | — | 否 | P1 |
| I04 | FluentTheme | 标题字体 | Segoe UI Variable Display, Segoe UI | 系统字体 | FluentTheme.xaml:123 | ⚠️ | ✅ | ⚠️ | ⚠️ | ⚠️ | 有回退，但变量字体可能缺失 | 保留（有回退） | — | 否 | P1 |

### 2.10 系统托盘

| 编号 | 页面/模块 | 控件/场景 | 当前资源 | 当前类型 | 资源位置 | Win10可靠 | Win11可靠 | 普通发布可靠 | SingleFile可靠 | 干净系统可靠 | 存在问题 | 建议风格 | 建议资源键 | 需重新生成 | 风险 |
|------|----------|----------|----------|----------|----------|-----------|-----------|-------------|---------------|-------------|----------|-------------|-----------|-----------|------|
| J01 | NotifyIconTrayService | 托盘图标 | tray.ico | ICO | NotifyIconTrayService.cs:44-52 | ✅ | ✅ | ✅ | ⚠️ | ✅ | SingleFile模式下文件路径可能不可用 | ICO | Tray.Icon.Idle | 否 | P1 |
| J02 | NotifyIconTrayService | 托盘图标回退 | SystemIcons.Application | 系统图标 | NotifyIconTrayService.cs:47 | ✅ | ✅ | ✅ | ✅ | ✅ | 回退图标不是品牌图标 | ICO | Tray.Icon.Idle | 是 | P3 |

### 2.11 状态图标（PNG）

| 编号 | 页面/模块 | 控件/场景 | 当前资源 | 当前类型 | 资源位置 | Win10可靠 | Win11可靠 | 普通发布可靠 | SingleFile可靠 | 干净系统可靠 | 存在问题 | 建议风格 | 建议资源键 | 需重新生成 | 风险 |
|------|----------|----------|----------|----------|----------|-----------|-----------|-------------|---------------|-------------|----------|-------------|-----------|-----------|------|
| K01 | Resources/status | 运行中状态 | running.png | PNG | csproj:36 | ✅ | ✅ | ✅ | ✅ | ✅ | PNG不适配主题色 | 风格C | Icon.State.Running | 是 | P2 |
| K02 | Resources/status | 暂停状态 | paused.png | PNG | csproj:37 | ✅ | ✅ | ✅ | ✅ | ✅ | PNG不适配主题色 | 风格C | Icon.State.Paused | 是 | P2 |
| K03 | Resources/status | 完成状态 | completed.png | PNG | csproj:38 | ✅ | ✅ | ✅ | ✅ | ✅ | PNG不适配主题色 | 风格C | Icon.State.Success | 是 | P2 |
| K04 | Resources/status | 失败状态 | failed.png | PNG | csproj:39 | ✅ | ✅ | ✅ | ✅ | ✅ | PNG不适配主题色 | 风格C | Icon.State.Error | 是 | P2 |
| K05 | Resources/status | 等待状态 | waiting.png | PNG | csproj:40 | ✅ | ✅ | ✅ | ✅ | ✅ | PNG不适配主题色 | 风格C | Icon.State.Waiting | 是 | P2 |

### 2.12 诊断窗口

| 编号 | 页面/模块 | 控件/场景 | 当前资源 | 当前类型 | 资源位置 | Win10可靠 | Win11可靠 | 普通发布可靠 | SingleFile可靠 | 干净系统可靠 | 存在问题 | 建议风格 | 建议资源键 | 需重新生成 | 风险 |
|------|----------|----------|----------|----------|----------|-----------|-----------|-------------|---------------|-------------|----------|-------------|-----------|-----------|------|
| L01 | RecordingTestWindow | 等宽字体 | Cascadia Mono, Consolas | 系统字体 | RecordingTestWindow.xaml:120 | ⚠️ | ✅ | ⚠️ | ⚠️ | ⚠️ | Cascadia Mono可能缺失，有Consolas回退 | 保留（有回退） | — | 否 | P1 |

---

## 三、问题分类汇总

### 3.1 P0 — 当前会显示方框或资源缺失（16项）

所有使用 `Segoe Fluent Icons` 的位置在 Windows 10 和干净系统上都会显示为方框字符。

**影响范围：**
- 标题栏：最小化、最大化/还原、关闭按钮
- 导航栏：折叠/展开按钮、所有导航项图标（预设、定时任务、日志、设置）
- 预设管理：新建、导入、运行、删除按钮
- 动作编辑器：鼠标、键盘、文本、延时、分组调色板图标
- 定时任务：新建按钮
- 录制：录制状态图标
- 全局控件：ComboBox 下拉箭头、CheckBox 勾选标记

**根本原因：**
项目直接使用 `FontFamily="Segoe Fluent Icons"` 配合 Unicode 私有区码点（&#xE7xx;、&#xE8xx;、&#xE9xx;），该字体仅在 Windows 11 和部分 Windows 10 更新中预装。

### 3.2 P1 — 部分系统/主题/发布模式下可能异常（4项）

- Segoe UI Variable 字体变体在 Win10 上可能缺失（有 Segoe UI 回退）
- tray.ico 在 SingleFile 发布模式下文件路径可能不可用
- Cascadia Mono 字体可能缺失（有 Consolas 回退）

### 3.3 P2 — 显示正常但风格不统一（9项）

- 空状态插画：3个页面复用同一张 empty-state.png
- 状态图标：5个 PNG 状态图标不适配主题色切换

### 3.4 P4 — 可选的视觉优化（3项）

- 应用主图标可升级为更高分辨率/更现代设计
- 托盘回退图标使用系统默认图标而非品牌图标
- 空状态插画可为每个页面定制

---

## 四、Segoe Fluent Icons 字符映射表

以下是项目中使用的所有 Segoe Fluent Icons 字符及其含义：

| Unicode | 字符 | 项目中的用途 | 建议语义资源键 |
|---------|------|-------------|---------------|
| U+E700 |  | 录制状态图标 | Icon.Recording.Start |
| U+E70D |  | ComboBox 下拉箭头 | Icon.Command.Filter (改用标准箭头) |
| U+E710 |  | 新建/添加按钮 | Icon.Command.Add |
| U+E739 |  | 最大化按钮 | Icon.WindowChrome.Maximize |
| U+E73E |  | CheckBox 勾选标记 | Icon.State.Success |
| U+E74D |  | 删除按钮 | Icon.Command.Delete |
| U+E765 |  | 键盘动作 | Icon.Action.KeyboardDown |
| U+E768 |  | 运行/播放 | Icon.Execution.Start |
| U+E76B |  | 折叠/展开 | Icon.Navigation.Collapse/Expand |
| U+E823 |  | 延时动作 | Icon.Action.Delay |
| U+E8B5 |  | 导入 | Icon.Command.Import |
| U+E8B7 |  | 分组 | Icon.Action.Group |
| U+E8BB |  | 关闭按钮 | Icon.WindowChrome.Close |
| U+E8D2 |  | 文本输入 | Icon.Action.TextInput |
| U+E923 |  | 还原按钮 | Icon.WindowChrome.Restore |
| U+E949 |  | 最小化按钮 | Icon.WindowChrome.Minimize |
| U+E962 |  | 鼠标动作 | Icon.Action.MouseMove |

---

## 五、Segoe UI 字体引用汇总

| 字体名称 | 使用位置 | 用途 | 风险评估 |
|----------|----------|------|----------|
| Segoe UI Variable Text | FluentTheme.xaml:114 | 窗口基础字体 | P1 — 有 Segoe UI 回退 |
| Segoe UI Variable Display | FluentTheme.xaml:123, 多个页面标题 | 页面标题字体 | P1 — 有 Segoe UI 回退 |
| Segoe UI | 多处回退 | 基础 UI 字体 | P0 级安全 — 所有 Windows 预装 |
| Microsoft YaHei UI | FluentTheme.xaml:114 | 中文回退 | P0 级安全 — 中文 Windows 预装 |
| Cascadia Mono | RecordingTestWindow.xaml:120 | 等宽字体 | P1 — 有 Consolas 回退 |
| Consolas | RecordingTestWindow.xaml:120 | 等宽回退 | P0 级安全 — 所有 Windows 预装 |

---

## 六、现有图片/图标文件清单

| 文件路径 | 格式 | 用途 | 引用方式 | 引用位置 |
|----------|------|------|----------|----------|
| Resources/app.ico | ICO | 应用主图标 | Resource (嵌入) | MainWindow.xaml:12,58, csproj:26 |
| Resources/tray.ico | ICO | 系统托盘图标 | Content (文件复制) | NotifyIconTrayService.cs:44 |
| Resources/empty-state.png | PNG | 空状态插画 | Resource (嵌入) | PresetLibraryView.xaml:78, SchedulePageView.xaml:63, LogBrowserView.xaml:25 |
| Resources/status/running.png | PNG | 运行状态图标 | Resource (嵌入) | csproj:36 |
| Resources/status/paused.png | PNG | 暂停状态图标 | Resource (嵌入) | csproj:37 |
| Resources/status/completed.png | PNG | 完成状态图标 | Resource (嵌入) | csproj:38 |
| Resources/status/failed.png | PNG | 失败状态图标 | Resource (嵌入) | csproj:39 |
| Resources/status/waiting.png | PNG | 等待状态图标 | Resource (嵌入) | csproj:40 |

---

## 七、C# 代码中的图标字符引用

以下位置在 C# 代码中通过字符串字面量设置图标字符，运行时依赖 Segoe Fluent Icons 字体：

| 文件 | 行号 | 代码 | 用途 |
|------|------|------|------|
| MainViewModel.cs | 31 | `"..."` (U+E8xx) | 预设导航图标 |
| MainViewModel.cs | 34 | `"..."` (U+E8xx) | 定时任务导航图标 |
| MainViewModel.cs | 37 | `"..."` (U+E8xx) | 日志导航图标 |
| MainViewModel.cs | 40 | `"..."` (U+E8xx) | 设置导航图标 |
| ActionEditorViewModel.cs | 121 | `""` | 鼠标动作图标 |
| ActionEditorViewModel.cs | 122 | `""` | 键盘动作图标 |
| ActionEditorViewModel.cs | 123 | `""` | 文本输入图标 |
| ActionEditorViewModel.cs | 124 | `""` | 延时动作图标 |
| ActionEditorViewModel.cs | 125 | `""` | 分组动作图标 |
| MainWindow.xaml.cs | 341-343 | `"..."` / `"..."` | 最大化/还原切换 |
| MainWindow.xaml.cs | 360 | `"..."` (U+E76B) | 导航折叠→展开 |
| MainWindow.xaml.cs | 365 | `"..."` (U+E76B) | 导航展开→折叠 |

---

## 八、结论

项目当前有 **16 处 P0 级视觉资源问题**，全部是由于直接使用 `Segoe Fluent Icons` 系统字体造成的。这些问题会导致：

1. 在 Windows 10（未安装该字体的版本）上显示方框
2. 在干净的 Windows 11 系统上可能因字体精简而显示方框
3. 在 SingleFile 发布模式下无法保证字体可用性

**核心修复方案：** 将所有 Segoe Fluent Icons 引用替换为随程序集打包的 WPF Geometry 资源，通过 `Path.Data` 绑定实现，颜色通过 `DynamicResource Brush` 控制。
