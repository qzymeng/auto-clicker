# Actorym 轻序 — 资源生成提示词

**生成日期：** 2026-07-24
**用途：** 为缺失或需要重新设计的视觉资源提供可复制的 AI 图像生成提示词

---

## 一、品牌专属资源

### 1. Actorym 应用主图标

【Actorym 应用主图标】
资源键：App.Icon
建议文件名：Actorym.ico
使用位置：窗口标题栏、任务栏、文件管理器、关于页
资源格式：ICO（包含 16/20/24/32/40/48/64/128/256 像素）
画布尺寸：256×256（主设计），多尺寸导出
透明背景：是
颜色模式：单色主色 + 渐变可选

设计提示词：
Design a modern, minimalist application icon for "Actorym" — a Windows desktop automation tool. The icon should convey: automation, action sequences, flow, execution, lightweight, and order. Use a clean Fluent Design style compatible with Windows 11. The icon should be a single cohesive symbol that suggests automated sequential actions — think of connected nodes, flowing arrows, or abstracted action chains. Use a primary blue color (#0F6CBD or similar Microsoft accent blue) with subtle depth. The shape should be recognizable at 16px and impressive at 256px. No text, no letter "A", no gears, no mouse cursors, no play buttons. Rounded corners, modern geometry, no shadows in the icon itself. Transparent background for ICO format.

禁止元素：
- 不要写入 Actorym 文字
- 不要写入字母 A
- 不要使用鼠标图标作为唯一主体
- 不要使用齿轮作为唯一主体
- 不要设计成普通播放按钮
- 不要设计成常见连点器图标
- 不要使用过度复杂的机械结构
- 不要使用写实材质

验收标准：
- 16px 时仍可识别轮廓
- 256px 时细节丰富
- 浅色和深色任务栏中都清晰
- 与 Windows 11 系统图标风格协调
- ICO 文件包含所有必需尺寸

---

### 2. Actorym 系统托盘空闲图标

【系统托盘空闲图标】
资源键：Tray.Icon.Idle
建议文件名：Tray-Idle.ico
使用位置：系统托盘（空闲状态）
资源格式：ICO（16/20/24/32 像素）
画布尺寸：32×32（主设计），多尺寸导出
透明背景：是
颜色模式：单色

设计提示词：
Design a minimal system tray icon for the "Actorym" automation tool in its idle state. The icon should be a simplified, small-size-optimized version of the main app icon. Use a single color — medium gray (#667085) for light taskbars, or consider how it looks on both light and dark taskbar backgrounds. The icon must be extremely simple to remain legible at 16x16 pixels. Suggest a subtle "paused" or "ready" feeling — perhaps a small abstract symbol with clean lines. No text, no complex shapes that blur at small sizes.

禁止元素：
- 不要使用复杂渐变
- 不要写入文字
- 不要使用过细线条（16px 时会消失）

验收标准：
- 16×16 清晰可辨
- 浅色任务栏（白色/浅灰背景）中可见
- 深色任务栏（黑色/深灰背景）中可见
- 不与常见应用托盘图标混淆

---

### 3. Actorym 系统托盘运行图标

【系统托盘运行图标】
资源键：Tray.Icon.Running
建议文件名：Tray-Running.ico
使用位置：系统托盘（运行状态）
资源格式：ICO（16/20/24/32 像素）
画布尺寸：32×32（主设计）
透明背景：是
颜色模式：单色（蓝色 #0F6CBD）

设计提示词：
Design a minimal system tray icon for "Actorym" indicating an active/running state. Use the same base shape as the idle icon but rendered in accent blue (#0F6CBD). Add a subtle visual cue of motion or activity — perhaps a small play triangle, a flowing arrow, or a pulsing dot integrated into the design. Must remain legible at 16x16 pixels on both light and dark taskbar backgrounds.

禁止元素：
- 不要使用动画效果（ICO 是静态的）
- 不要使用与空闲图标差异过大的形状

验收标准：
- 与空闲图标明显区分
- 16×16 清晰可辨
- 浅色和深色任务栏中都可见

---

### 4. Actorym 系统托盘暂停图标

【系统托盘暂停图标】
资源键：Tray.Icon.Paused
建议文件名：Tray-Paused.ico
使用位置：系统托盘（暂停状态）
资源格式：ICO（16/20/24/32 像素）
画布尺寸：32×32（主设计）
透明背景：是
颜色模式：单色（橙色/黄色 #D97706）

设计提示词：
Design a minimal system tray icon for "Actorym" indicating a paused state. Use the same base shape as the idle icon but rendered in warning orange/amber (#D97706). Include a subtle pause indicator — two small vertical bars or a similar universally recognized pause symbol integrated into the design. Must be legible at 16x16 pixels.

禁止元素：
- 不要使用红色（红色留给错误状态）

验收标准：
- 与空闲和运行图标明显区分
- 16×16 清晰可辨

---

### 5. Actorym 系统托盘错误图标

【系统托盘错误图标】
资源键：Tray.Icon.Error
建议文件名：Tray-Error.ico
使用位置：系统托盘（错误状态）
资源格式：ICO（16/20/24/32 像素）
画布尺寸：32×32（主设计）
透明背景：是
颜色模式：单色（红色 #D13438）

设计提示词：
Design a minimal system tray icon for "Actorym" indicating an error state. Use the same base shape as the idle icon but rendered in danger red (#D13438). Include a subtle error indicator — a small exclamation mark or warning triangle integrated into the design. Must be legible at 16x16 pixels on both light and dark taskbar backgrounds.

禁止元素：
- 不要使用过于刺眼的纯红色

验收标准：
- 与所有其他状态图标明显区分
- 16×16 清晰可辨
- 传达紧急/错误感

---

## 二、空状态插画

### 6. 预设列表空状态插画

【预设列表空状态】
资源键：Illustration.Empty.Presets
建议文件名：Empty-Presets.svg
使用位置：PresetLibraryView 空状态区域
资源格式：SVG
画布尺寸：240×240（显示尺寸 120×120）
透明背景：是
颜色模式：使用项目主题色（#0F6CBD 蓝色为主，#667085 灰色辅助）

设计提示词：
Create a clean, modern flat illustration for an empty presets list in a desktop automation tool. The illustration should depict the concept of "no presets yet" — show an abstract document or list with a subtle plus icon, suggesting the user can create their first preset. Use a minimal color palette: primary blue (#0F6CBD), light blue (#EAF3FF), medium gray (#667085), and light gray (#F3F6FA). Windows 11 Fluent Design style with rounded shapes, no gradients or minimal subtle gradients. The illustration should feel welcoming and guide the user to take action. No text in the illustration. Clean vector style, no pixel effects.

禁止元素：
- 不要写入任何文字
- 不要使用写实风格
- 不要使用过多颜色（最多 3-4 种）
- 不要使用复杂场景

验收标准：
- SVG 格式，viewBox="0 0 240 240"
- 无编辑器元数据
- 缩放到 120px 仍清晰
- 与 Fluent Design 风格协调

---

### 7. 定时任务空状态插画

【定时任务空状态】
资源键：Illustration.Empty.Schedules
建议文件名：Empty-Schedules.svg
使用位置：SchedulePageView 空状态区域
资源格式：SVG
画布尺寸：240×240（显示尺寸 120×120）
透明背景：是
颜色模式：同上

设计提示词：
Create a clean, modern flat illustration for an empty scheduled tasks list. The illustration should depict the concept of "no scheduled tasks yet" — show an abstract clock or calendar with a subtle automation symbol, suggesting the user can schedule their first task. Use the same color palette as the presets empty state: primary blue (#0F6CBD), light blue (#EAF3FF), medium gray (#667085). Windows 11 Fluent Design style. No text. The illustration should feel calm and organized, suggesting time-based automation.

禁止元素：
- 不要写入任何文字
- 不要使用过于具象的时钟（避免与系统时钟混淆）

验收标准：
- SVG 格式，viewBox="0 0 240 240"
- 与预设空状态插画风格统一
- 缩放到 120px 仍清晰

---

### 8. 日志空状态插画

【日志空状态】
资源键：Illustration.Empty.Logs
建议文件名：Empty-Logs.svg
使用位置：LogBrowserView 空状态区域
资源格式：SVG
画布尺寸：240×240（显示尺寸 120×120）
透明背景：是
颜色模式：同上

设计提示词：
Create a clean, modern flat illustration for an empty execution log list. The illustration should depict the concept of "no logs yet" — show an abstract document or scroll with lines representing log entries, but empty/minimal. Suggest that logs will appear here after running presets. Same color palette: primary blue (#0F6CBD), light blue (#EAF3FF), medium gray (#667085). Windows 11 Fluent Design style. No text.

禁止元素：
- 不要写入任何文字
- 不要使用过于具象的纸张

验收标准：
- SVG 格式，viewBox="0 0 240 240"
- 与其他空状态插画风格统一

---

### 9. 搜索无结果插画

【搜索无结果】
资源键：Illustration.Empty.Search
建议文件名：Empty-Search.svg
使用位置：搜索无结果提示区域
资源格式：SVG
画布尺寸：240×240（显示尺寸 120×120）
透明背景：是
颜色模式：同上

设计提示词：
Create a clean, modern flat illustration for "no search results found". Show an abstract magnifying glass with an empty or minimal content area inside/next to it. Convey the feeling of "searched but nothing matched". Same color palette: primary blue (#0F6CBD), light blue (#EAF3FF), medium gray (#667085). Windows 11 Fluent Design style. No text.

禁止元素：
- 不要写入任何文字
- 不要使用悲伤/负面表情

验收标准：
- SVG 格式
- 与其他空状态插画风格统一
- 传达"无结果"但不传达"错误"

---

### 10. 加载失败/文件损坏插画

【加载失败】
资源键：Illustration.Error.Loading
建议文件名：Error-Loading.svg
使用位置：文件损坏/加载失败提示
资源格式：SVG
画布尺寸：240×240（显示尺寸 120×120）
透明背景：是
颜色模式：使用警告色（#D97706 橙色为主）

设计提示词：
Create a clean, modern flat illustration for a "file loading error" or "file corrupted" state. Show an abstract broken document or file with a subtle warning indicator. Convey that something went wrong with loading but in a non-scary, helpful way. Use warning orange (#D97706) as the accent color instead of the usual blue, with neutral grays. Windows 11 Fluent Design style. No text.

禁止元素：
- 不要使用恐怖/吓人的图像
- 不要使用过于复杂的损坏效果

验收标准：
- SVG 格式
- 传达"有问题"但不传达"危险"
- 与其他插画风格基本协调（允许颜色差异）

---

## 三、通用图标（建议从开源库获取或手动绘制）

以下图标按三种风格分类处理：

### 风格 B：像素对齐 Geometry（10×10 画布，手动绘制）

这些图标形状极简，**直接用 WPF Path Data 手动编写**，无需从外部获取：

| 图标 | 资源键 | 绘制要点 |
|------|--------|----------|
| 最小化 | Icon.WindowChrome.Minimize | 水平线 M2,5 L8,5 stroke=1 |
| 最大化 | Icon.WindowChrome.Maximize | 方框 M2,2 H8 V8 H2 Z stroke=1 |
| 还原 | Icon.WindowChrome.Restore | 重叠方框，前景框偏移(1,1) |
| 关闭 | Icon.WindowChrome.Close | × 号 M2,2 L8,8 M8,2 L2,8 stroke=1.2 |
| 左箭头 | Icon.Navigation.Collapse | M6,2 L2,5 L6,8 stroke=1.2 |
| 右箭头 | Icon.Navigation.Expand | M3,2 L7,5 L3,8 stroke=1.2 |
| 下拉箭头 | Icon.Command.DropdownArrow | M3,4 L5,6 L7,4 stroke=1.2 |

### 风格 A：Fluent Regular 线性（24×24 画布）

建议从 **Fluent UI System Icons**（MIT 许可）获取 SVG，然后转换为 WPF Geometry：

| 图标 | 资源键 | Fluent UI 图标名 |
|------|--------|-----------------|
| + 号 | Icon.Command.Add | `add` / `add-regular` |
| 导入 | Icon.Command.Import | `arrow-import` / `arrow-download-regular` |
| 垃圾桶 | Icon.Command.Delete | `delete` / `delete-regular` |
| 播放 | Icon.Execution.Start | `play` / `play-regular` |
| 预设导航 | Icon.Navigation.Presets | `document-list` / `stack-regular` |
| 定时导航 | Icon.Navigation.Schedules | `clock` / `calendar-clock-regular` |
| 日志导航 | Icon.Navigation.Logs | `document-text` / `list-regular` |
| 设置导航 | Icon.Navigation.Settings | `settings` / `settings-regular` |
| 鼠标 | Icon.Action.MouseMove | `cursor` / `mouse-regular` |
| 键盘 | Icon.Action.KeyboardDown | `keyboard` / `keyboard-regular` |
| 文本 | Icon.Action.TextInput | `text` / `text-regular` |
| 延时 | Icon.Action.Delay | `timer` / `clock-regular` |
| 分组 | Icon.Action.Group | `folder` / `folder-regular` |

### 风格 C：填充图标（24×24 画布）

| 图标 | 资源键 | Fluent UI 图标名 |
|------|--------|-----------------|
| 勾选 | Icon.State.Success | `checkmark-circle` / `checkmark-circle-filled` |
| 运行 | Icon.State.Running | `play-circle` / `play-circle-filled` |
| 暂停 | Icon.State.Paused | `pause-circle` / `pause-circle-filled` |
| 错误 | Icon.State.Error | `error-circle` / `error-circle-filled` |
| 等待 | Icon.State.Waiting | `clock` / `clock-filled` |
| 录制 | Icon.Recording.Start | `record` / `circle-filled` |

---

## 四、资源文件组织建议

```
AutoFlow.App/
├── Assets/
│   ├── Branding/
│   │   ├── Actorym.ico          ← 应用主图标（含多尺寸）
│   │   ├── Actorym-256.png      ← 高清预览用
│   │   └── Actorym.svg          ← 矢量源文件
│   │
│   ├── Tray/
│   │   ├── Tray-Idle.ico        ← 托盘空闲
│   │   ├── Tray-Running.ico     ← 托盘运行中
│   │   ├── Tray-Paused.ico      ← 托盘暂停
│   │   └── Tray-Error.ico       ← 托盘错误
│   │
│   ├── Illustrations/
│   │   ├── Empty-Presets.svg    ← 预设空状态
│   │   ├── Empty-Schedules.svg  ← 定时任务空状态
│   │   ├── Empty-Logs.svg       ← 日志空状态
│   │   ├── Empty-Search.svg     ← 搜索无结果
│   │   └── Error-Loading.svg    ← 加载失败
│   │
│   └── Icons/
│       └── Source/              ← 原始 SVG 源文件
│           ├── icon-minimize.svg
│           ├── icon-maximize.svg
│           └── ...
│
├── Themes/
│   ├── FluentTheme.xaml         ← 现有主题（需修改）
│   ├── IconGeometries.xaml      ← 新增：所有 Geometry 资源
│   ├── IconStyles.xaml          ← 新增：图标通用样式
│   ├── IconBrushes.xaml         ← 新增：图标颜色资源
│   └── Illustrations.xaml       ← 新增：插画资源引用
│
└── Resources/
    ├── app.ico                  ← 现有（可替换为新设计）
    ├── tray.ico                 ← 现有（可替换为新设计）
    ├── empty-state.png          ← 现有（将被 SVG 替代）
    └── status/                  ← 现有（将被 Geometry 替代）
        ├── running.png
        ├── paused.png
        ├── completed.png
        ├── failed.png
        └── waiting.png
```
