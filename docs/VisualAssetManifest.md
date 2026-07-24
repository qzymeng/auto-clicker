# Actorym 轻序 — 视觉资源清单

**生成日期：** 2026-07-24
**用途：** 定义所有视觉资源的标准化资源键、文件名和使用位置

---

## 一、图标风格规范

项目图标分为三类风格，各有独立的尺寸和绘制规范：

### 风格 A：Fluent Regular 线性图标（导航 + 工具按钮）

- **画布：** 24×24
- **风格：** 线性描边，圆角端点/连接
- **stroke-width：** 1.5
- **fill：** none（纯描边）
- **颜色：** 通过 `IconForegroundBrush` 控制
- **适用：** 导航图标、命令按钮图标、动作编辑器图标

### 风格 B：像素对齐 Geometry（窗口控制）

- **画布：** 10×10（小尺寸专用，非 24×24）
- **风格：** 简洁几何，整数坐标，像素对齐
- **stroke-width：** 1（整数，避免模糊）
- **fill：** none 或纯色（视具体图标）
- **颜色：** 通过 `IconForegroundBrush` 控制
- **适用：** 最小化、最大化、还原、关闭、导航折叠/展开箭头
- **注意：** 使用 `SnapsToDevicePixels="True"` + `UseLayoutRounding="True"`

### 风格 C：填充图标（录制 + 状态指示）

- **画布：** 24×24
- **风格：** 实心填充，强调视觉重量
- **fill：** 使用对应状态色 Brush
- **颜色：** 运行=蓝色、暂停=橙色、成功=绿色、错误=红色、录制=红色
- **适用：** 录制指示、执行状态徽章、Checkbox 勾选

---

## 二、WPF Geometry 图标资源（需新建）

所有图标存放在 `Themes/IconGeometries.xaml`，按风格分组。

### 2.1 窗口控制图标（风格 B：像素对齐，10×10 画布）

| 资源键 | 语义 | 建议文件名 | 使用位置 | 绘制要点 |
|--------|------|-----------|----------|----------|
| `Icon.WindowChrome.Minimize` | 最小化 | icon-minimize.svg | MainWindow 最小化按钮 | 水平线 y=5, x1=2, x2=8, stroke=1 |
| `Icon.WindowChrome.Maximize` | 最大化 | icon-maximize.svg | MainWindow 最大化按钮 | 方框 x=2,y=2,w=6,h=6, stroke=1, rx=1 |
| `Icon.WindowChrome.Restore` | 还原 | icon-restore.svg | MainWindow 还原按钮(C#动态) | 重叠方框，前景框偏移(1,1) |
| `Icon.WindowChrome.Close` | 关闭 | icon-close.svg | MainWindow 关闭按钮 | × 号两条对角线，stroke=1.2 |
| `Icon.Navigation.Collapse` | 折叠导航栏 | icon-collapse.svg | 导航折叠按钮 | 左箭头 polyline, stroke=1.2 |
| `Icon.Navigation.Expand` | 展开导航栏 | icon-expand.svg | 导航展开按钮(C#动态) | 右箭头 polyline, stroke=1.2 |
| `Icon.Command.DropdownArrow` | 下拉箭头 | icon-dropdown.svg | ComboBox 下拉 | 向下小箭头 polyline, stroke=1.2 |

### 2.2 导航图标（风格 A：Fluent Regular 线性，24×24 画布）

| 资源键 | 语义 | 建议文件名 | 使用位置 | 绘制要点 |
|--------|------|-----------|----------|----------|
| `Icon.Navigation.Presets` | 预设管理 | icon-presets.svg | 导航栏-预设 | 堆叠文档，stroke=1.5, fill=none |
| `Icon.Navigation.Schedules` | 定时任务 | icon-schedules.svg | 导航栏-定时任务 | 时钟轮廓，stroke=1.5, fill=none |
| `Icon.Navigation.Logs` | 日志浏览 | icon-logs.svg | 导航栏-日志 | 文档列表，stroke=1.5, fill=none |
| `Icon.Navigation.Settings` | 设置 | icon-settings.svg | 导航栏-设置 | 齿轮轮廓，stroke=1.5, fill=none |

### 2.3 通用命令图标（风格 A：Fluent Regular 线性，24×24 画布）

| 资源键 | 语义 | 建议文件名 | 使用位置 | 绘制要点 |
|--------|------|-----------|----------|----------|
| `Icon.Command.Add` | 新建/添加 | icon-add.svg | 预设新建、定时任务新建 | + 号，stroke=1.5 |
| `Icon.Command.Import` | 导入 | icon-import.svg | 预设导入 | 向内箭头+文档，stroke=1.5 |
| `Icon.Command.Delete` | 删除 | icon-delete.svg | 预设删除 | 垃圾桶轮廓，stroke=1.5 |

### 2.4 执行控制图标（风格 A：Fluent Regular 线性，24×24 画布）

| 资源键 | 语义 | 建议文件名 | 使用位置 | 绘制要点 |
|--------|------|-----------|----------|----------|
| `Icon.Execution.Start` | 开始执行 | icon-start.svg | 预设运行按钮 | 播放三角轮廓，stroke=1.5 |

### 2.5 动作编辑器图标（风格 A：Fluent Regular 线性，24×24 画布）

| 资源键 | 语义 | 建议文件名 | 使用位置 | 绘制要点 |
|--------|------|-----------|----------|----------|
| `Icon.Action.MouseMove` | 鼠标动作 | icon-mouse.svg | 动作编辑器调色板 | 鼠标指针轮廓，stroke=1.5 |
| `Icon.Action.KeyboardDown` | 键盘动作 | icon-keyboard.svg | 动作编辑器调色板 | 键盘轮廓，stroke=1.5 |
| `Icon.Action.TextInput` | 文本输入 | icon-text.svg | 动作编辑器调色板 | 文本行线条，stroke=1.5 |
| `Icon.Action.Delay` | 延时动作 | icon-delay.svg | 动作编辑器调色板 | 沙漏/时钟轮廓，stroke=1.5 |
| `Icon.Action.Group` | 动作分组 | icon-group.svg | 动作编辑器调色板 | 文件夹轮廓，stroke=1.5 |

### 2.6 录制图标（风格 C：填充，24×24 画布）

| 资源键 | 语义 | 建议文件名 | 使用位置 | 绘制要点 |
|--------|------|-----------|----------|----------|
| `Icon.Recording.Start` | 录制中 | icon-recording.svg | 录制状态窗口 | 实心圆形 fill=红色，录制指示 |

### 2.7 状态图标（风格 C：填充，24×24 画布）

| 资源键 | 语义 | 建议文件名 | 使用位置 | 绘制要点 |
|--------|------|-----------|----------|----------|
| `Icon.State.Success` | 成功/勾选 | icon-check-fill.svg | CheckBox 勾选、完成状态 | 实心圆+白色勾号 |
| `Icon.State.Running` | 运行中 | icon-running-fill.svg | 状态指示 | 实心圆+白色播放三角 |
| `Icon.State.Paused` | 暂停 | icon-paused-fill.svg | 状态指示 | 实心圆+白色双竖线 |
| `Icon.State.Error` | 错误/失败 | icon-error-fill.svg | 状态指示 | 实心圆+白色×号 |
| `Icon.State.Waiting` | 等待 | icon-waiting-fill.svg | 状态指示 | 实心圆+白色时钟 |

---

## 二、品牌图标资源（需新建或重新设计）

| 资源键 | 语义 | 建议文件名 | 格式 | 尺寸 | 使用位置 |
|--------|------|-----------|------|------|----------|
| `App.Icon` | 应用主图标 | Actorym.ico | ICO | 16-256px 多尺寸 | 窗口标题栏、任务栏、文件管理器 |
| `Tray.Icon.Idle` | 托盘-空闲 | Tray-Idle.ico | ICO | 16-32px | 系统托盘空闲状态 |
| `Tray.Icon.Running` | 托盘-运行中 | Tray-Running.ico | ICO | 16-32px | 系统托盘运行状态(未来) |
| `Tray.Icon.Paused` | 托盘-暂停 | Tray-Paused.ico | ICO | 16-32px | 系统托盘暂停状态(未来) |
| `Tray.Icon.Error` | 托盘-错误 | Tray-Error.ico | ICO | 16-32px | 系统托盘错误状态(未来) |

---

## 三、插画资源（需新建）

| 资源键 | 语义 | 建议文件名 | 格式 | 尺寸 | 使用位置 |
|--------|------|-----------|------|------|----------|
| `Illustration.Empty.Presets` | 预设列表为空 | Empty-Presets.svg | SVG | 120-240px | PresetLibraryView 空状态 |
| `Illustration.Empty.Schedules` | 定时任务为空 | Empty-Schedules.svg | SVG | 120-240px | SchedulePageView 空状态 |
| `Illustration.Empty.Logs` | 日志为空 | Empty-Logs.svg | SVG | 120-240px | LogBrowserView 空状态 |
| `Illustration.Empty.Search` | 搜索无结果 | Empty-Search.svg | SVG | 120-240px | 搜索无结果(未来) |
| `Illustration.Error.Loading` | 加载失败 | Error-Loading.svg | SVG | 120-240px | 文件损坏/加载失败(未来) |

---

## 四、Brush 资源（需新建）

存放在 `Themes/IconBrushes.xaml`，用于控制图标颜色适配主题。

| 资源键 | 用途 | 浅色模式值 | 深色模式值 |
|--------|------|-----------|-----------|
| `IconForegroundBrush` | 常规图标前景（线性+窗口控制） | #1B1B1F | #FFFFFF |
| `IconForegroundSecondaryBrush` | 次要图标前景 | #667085 | #A0A5AD |
| `IconForegroundDisabledBrush` | 禁用图标前景 | #1B1B1F (40%透明) | #FFFFFF (40%透明) |
| `AccentIconBrush` | 强调图标 | #0F6CBD | #4BA3E3 |
| `SuccessIconBrush` | 成功状态图标（填充） | #16A34A | #22C55E |
| `WarningIconBrush` | 警告状态图标（填充） | #D97706 | #F59E0B |
| `ErrorIconBrush` | 错误状态图标（填充） | #D13438 | #EF4444 |
| `RecordingIconBrush` | 录制指示（填充） | #D13438 | #EF4444 |
| `RunningIconBrush` | 运行状态（填充） | #0F6CBD | #4BA3E3 |
| `PausedIconBrush` | 暂停状态（填充） | #D97706 | #F59E0B |

---

## 五、图标样式（需新建）

存放在 `Themes/IconStyles.xaml`，三类图标各一个基础样式。

### 样式 A：FluentRegularIconStyle（线性图标）

```xml
<Style x:Key="FluentRegularIconStyle" TargetType="Path">
    <Setter Property="Width" Value="20"/>
    <Setter Property="Height" Value="20"/>
    <Setter Property="Stretch" Value="Uniform"/>
    <Setter Property="Stroke" Value="{DynamicResource IconForegroundBrush}"/>
    <Setter Property="StrokeThickness" Value="1.5"/>
    <Setter Property="StrokeStartLineCap" Value="Round"/>
    <Setter Property="StrokeEndLineCap" Value="Round"/>
    <Setter Property="StrokeLineJoin" Value="Round"/>
    <Setter Property="Fill" Value="None"/>
    <Setter Property="SnapsToDevicePixels" Value="True"/>
</Style>
```

### 样式 B：WindowControlIconStyle（窗口控制，像素对齐）

```xml
<Style x:Key="WindowControlIconStyle" TargetType="Path">
    <Setter Property="Width" Value="10"/>
    <Setter Property="Height" Value="10"/>
    <Setter Property="Stretch" Value="None"/>
    <Setter Property="Stroke" Value="{DynamicResource IconForegroundBrush}"/>
    <Setter Property="StrokeThickness" Value="1"/>
    <Setter Property="StrokeStartLineCap" Value="Square"/>
    <Setter Property="StrokeEndLineCap" Value="Square"/>
    <Setter Property="StrokeLineJoin" Value="Miter"/>
    <Setter Property="Fill" Value="None"/>
    <Setter Property="SnapsToDevicePixels" Value="True"/>
    <Setter Property="UseLayoutRounding" Value="True"/>
</Style>
```

### 样式 C：FilledStateIconStyle（填充状态图标）

```xml
<Style x:Key="FilledStateIconStyle" TargetType="Path">
    <Setter Property="Width" Value="16"/>
    <Setter Property="Height" Value="16"/>
    <Setter Property="Stretch" Value="Uniform"/>
    <Setter Property="Fill" Value="{DynamicResource AccentIconBrush}"/>
    <Setter Property="Stroke" Value="None"/>
    <Setter Property="SnapsToDevicePixels" Value="True"/>
</Style>
```

---

## 五、XAML 文件修改清单

以下文件需要修改以替换 Segoe Fluent Icons 引用：

| 文件 | 当前引用数 | 修改内容 |
|------|-----------|----------|
| `MainWindow.xaml` | 5处 | 标题栏按钮图标、导航折叠按钮、导航项模板 |
| `MainWindow.xaml.cs` | 4处 | C#动态设置图标字符的代码 |
| `MainViewModel.cs` | 4处 | 导航项 Glyph 字段 |
| `PresetLibraryView.xaml` | 4处 | 新建/导入/运行/删除按钮图标 |
| `ActionEditorView.xaml` | 1处 | 调色板图标模板 |
| `ActionEditorViewModel.cs` | 10处 | 调色板 Glyph 字段(构造+OnCultureChanged) |
| `SchedulePageView.xaml` | 1处 | 新建任务按钮图标 |
| `RecordingStatusWindow.xaml` | 1处 | 录制状态图标 |
| `FluentTheme.xaml` | 2处 | ComboBox箭头、CheckBox勾选 |

**总计：** 32 处修改

---

## 六、新增文件清单

| 文件路径 | 用途 |
|----------|------|
| `Themes/IconGeometries.xaml` | 所有 WPF Geometry 图标资源 |
| `Themes/IconBrushes.xaml` | 图标颜色 Brush 资源 |
| `Themes/IconStyles.xaml` | 图标通用样式 |
| `Themes/Illustrations.xaml` | 插画资源(如用 Geometry 实现) |
| `Assets/Icons/Source/*.svg` | 原始 SVG 源文件(备份) |
| `Assets/Branding/Actorym.ico` | 品牌主图标 |
| `Assets/Branding/Actorym.svg` | 品牌主图标矢量源 |
| `Assets/Tray/Tray-Idle.ico` | 托盘空闲图标 |
| `Assets/Illustrations/*.svg` | 空状态插画 SVG |
