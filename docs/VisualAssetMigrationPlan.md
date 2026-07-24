# Actorym 轻序 — 视觉资源迁移计划

**生成日期：** 2026-07-24
**目标：** 将所有依赖系统字体的图标替换为随程序集打包的 WPF Geometry 资源

---

## 图标风格分类

迁移按三种风格分组处理：

| 风格 | 适用场景 | 画布 | 绘制方式 |
|------|----------|------|----------|
| **A — Fluent Regular 线性** | 导航、命令、动作编辑器 | 24×24 | stroke=1.5, fill=none, 圆角端点 |
| **B — 像素对齐 Geometry** | 窗口控制、折叠/展开箭头、下拉箭头 | 10×10 | stroke=1~1.2, 整数坐标, SnapsToDevicePixels |
| **C — 填充图标** | 录制指示、执行状态、Checkbox 勾选 | 24×24 | 实心填充, 状态色 Brush |

---

## 阶段一：解决 P0 图标方框问题

**目标：** 消除所有在 Windows 10 和干净系统上显示方框的图标

### Task 1.1：创建基础资源文件 ✅

**目标：** 建立图标资源基础设施（三类风格）
**涉及文件：**
- `Themes/IconGeometries.xaml` — 新建，所有 Geometry 资源（按风格 A/B/C 分组）✅
- `Themes/IconBrushes.xaml` — 新建，图标颜色 Brush ✅
- `Themes/IconStyles.xaml` — 新建，三类图标样式（FluentRegularIconStyle / WindowControlIconStyle / FilledStateIconStyle）✅
- `App.xaml` — 修改，添加 ResourceDictionary 引用 ✅

**具体步骤：**
- [x] 1. 创建 `IconGeometries.xaml`，按三类风格分组定义 StreamGeometry：
  - **风格 B 组（10×10 像素对齐）：** 窗口控制（最小化/最大化/还原/关闭）、折叠/展开箭头、下拉箭头
  - **风格 A 组（24×24 线性）：** 导航图标（预设/定时/日志/设置）、命令图标（添加/导入/删除）、执行图标（开始）、动作编辑器图标（鼠标/键盘/文本/延时/分组）
  - **风格 C 组（24×24 填充）：** 录制指示、状态图标（成功/运行/暂停/错误/等待）、CheckBox 勾选
- [x] 2. 创建 `IconBrushes.xaml`，定义浅色/深色/状态颜色 Brush（含 RecordingIconBrush、RunningIconBrush、PausedIconBrush）
- [x] 3. 创建 `IconStyles.xaml`，定义三个基础样式：
  - `FluentRegularIconStyle` — 20×20, Stroke=IconForegroundBrush, StrokeThickness=1.5, Round cap
  - `WindowControlIconStyle` — 10×10, Stroke=IconForegroundBrush, StrokeThickness=1, Square cap, SnapsToDevicePixels
  - `FilledStateIconStyle` — 16×16, Fill=对应状态色Brush, Stroke=None
- [x] 4. 在 `App.xaml` 中添加 MergedDictionaries 引用

**验证方式：** 项目编译通过，新 XAML 文件无语法错误
**是否影响公共样式：** 否（新增文件）
**是否影响主题：** 否（新增文件）
**是否影响打包：** 否（XAML ResourceDictionary 自动嵌入）
**是否需要人工审核：** 是 — 确认 Geometry 路径数据的视觉正确性
**推荐测试方法：** 在 XAML 预览中确认每个 Geometry 显示正确
**回滚方法：** 删除新增文件，恢复 App.xaml

---

### Task 1.2：替换标题栏窗口控制按钮（风格 B：像素对齐）

**目标：** 将最小化、最大化、还原、关闭按钮从字体图标替换为风格 B 像素对齐 Geometry
**涉及文件：**
- `MainWindow.xaml` — 修改 4 处 TextBlock 为 Path（使用 WindowControlIconStyle）
- `MainWindow.xaml.cs` — 修改 MaximizeIcon 和 NavToggleIcon 的动态设置逻辑

**具体步骤：**
- [ ] 1. 将最小化按钮的 `TextBlock(FontFamily=Segoe Fluent Icons, Text=&#xE949;)` 替换为 `Path Style={StaticResource WindowControlIconStyle} Data={StaticResource Icon.WindowChrome.Minimize}`
- [ ] 2. 将最大化按钮的 `TextBlock` 替换为 `Path`，保留 x:Name="MaximizeIcon" 用于 C# 动态切换
- [ ] 3. 将关闭按钮的 `TextBlock` 替换为 `Path`
- [ ] 4. 修改 `MainWindow.xaml.cs` 中 `OnWindowStateChanged` 方法，从设置 `TextBlock.Text` 改为设置 `Path.Data`
- [ ] 5. 修改 `ApplyNavigationState` 方法，从设置 `TextBlock.Text` 改为设置 `Path.Data`

**验证方式：**
- 最小化、最大化、还原、关闭按钮在浅色主题下正常显示
- 点击最大化后图标切换为还原，再点击还原后切换回最大化
- 按钮悬停、按下状态正常
- 深色主题下图标颜色正确

**是否影响公共样式：** 否
**是否影响主题：** 否
**是否影响打包：** 否
**是否需要人工审核：** 是 — 确认按钮功能完全不变
**推荐测试方法：**
- Windows 10 x64 干净系统验证无方框
- 浅色/深色主题切换验证颜色
- 最大化/还原切换验证动态图标
**回滚方法：** Git 回滚 MainWindow.xaml 和 MainWindow.xaml.cs

---

### Task 1.3：替换导航栏图标（风格 B 折叠按钮 + 风格 A 导航项）

**目标：** 将导航折叠按钮（风格 B）和所有导航项图标（风格 A）从字体图标替换为 Geometry
**涉及文件：**
- `MainWindow.xaml` — 修改导航折叠按钮 TextBlock（风格 B）、导航项 DataTemplate（风格 A）
- `MainWindow.xaml.cs` — 修改 NavToggleIcon 动态设置
- `MainViewModel.cs` — 修改 NavigationItem 的 Glyph 为 Geometry 资源键

**具体步骤：**
- [ ] 1. 将导航折叠按钮的 `TextBlock(FontFamily=Segoe Fluent Icons, Text=&#xE76B;)` 替换为 `Path`
- [ ] 2. 将导航项 DataTemplate 中的 `TextBlock(FontFamily=Segoe Fluent Icons, Text={Binding Glyph})` 替换为 `Path Data={Binding GlyphGeometry}`
- [ ] 3. 修改 `NavigationItem` 类：将 `string Glyph` 改为 `string GlyphGeometryKey`（或添加 Geometry 属性）
- [ ] 4. 修改 `MainViewModel.cs` 中 4 个导航项的初始化，使用 Geometry 资源键代替 Unicode 字符
- [ ] 5. 修改 `MainWindow.xaml.cs` 中 `ApplyNavigationState` 方法

**替代方案（更简洁）：**
- 不修改 NavigationItem 类，而是在 XAML DataTemplate 中使用 DataTrigger 根据 Title 切换 Geometry
- 或者在 NavigationItem 中存储 Geometry 资源键字符串，在 XAML 中通过 Converter 转换为 StaticResource

**验证方式：**
- 4 个导航项图标正确显示
- 折叠/展开按钮切换正确
- 折叠后只显示图标，展开后显示图标+文字
- 导航切换功能正常

**是否影响公共样式：** 否
**是否影响主题：** 否
**是否影响打包：** 否
**是否需要人工审核：** 是 — 确认 NavigationItem 模型修改不影响序列化
**推荐测试方法：**
- 折叠/展开导航栏验证图标切换
- 4 个页面切换验证导航功能
- Windows 10 干净系统验证无方框
**回滚方法：** Git 回滚相关文件

---

### Task 1.4：替换预设管理页按钮图标（风格 A）

**目标：** 将新建、导入、运行、删除按钮图标从字体图标替换为风格 A 线性 Geometry
**涉及文件：**
- `PresetLibraryView.xaml` — 修改 4 处 TextBlock 为 Path

**具体步骤：**
- [ ] 1. 新建预设按钮：`TextBlock → Path Data={StaticResource Icon.Command.Add}`
- [ ] 2. 导入预设按钮：`TextBlock → Path Data={StaticResource Icon.Command.Import}`
- [ ] 3. 运行预设按钮：`TextBlock → Path Data={StaticResource Icon.Execution.Start}`
- [ ] 4. 删除预设按钮：`TextBlock → Path Data={StaticResource Icon.Command.Delete}`

**验证方式：** 4 个按钮图标正确显示，颜色与原设计一致
**是否影响公共样式：** 否
**是否影响主题：** 否
**是否影响打包：** 否
**是否需要人工审核：** 是 — 确认按钮命令绑定不变
**推荐测试方法：** 点击每个按钮验证功能正常
**回滚方法：** Git 回滚 PresetLibraryView.xaml

---

### Task 1.5：替换全局控件图标（风格 B 箭头 + 风格 C 勾选）

**目标：** 将 ComboBox 箭头（风格 B）和 CheckBox 勾选（风格 C）从字体图标替换为 Geometry
**涉及文件：**
- `FluentTheme.xaml` — 修改 ComboBoxToggleButtonTemplate 中的箭头、CheckBox 模板中的勾选

**具体步骤：**
- [ ] 1. ComboBox 箭头：`TextBlock(FontFamily=Segoe Fluent Icons, Text=&#xE70D;) → Path Data={StaticResource Icon.Command.DropdownArrow}`
- [ ] 2. CheckBox 勾选：`TextBlock(FontFamily=Segoe Fluent Icons, Text=&#xE73E;) → Path Data={StaticResource Icon.State.Success}`

**验证方式：**
- 所有 ComboBox 下拉箭头正常显示
- 所有 CheckBox 勾选正常显示
- ComboBox 下拉/选择功能正常
- CheckBox 选中/取消功能正常

**是否影响公共样式：** 是 — 影响所有 ComboBox 和 CheckBox
**是否影响主题：** 是 — FluentTheme.xaml 是全局主题
**是否影响打包：** 否
**是否需要人工审核：** 是 — 这是影响范围最大的修改
**推荐测试方法：**
- 遍历所有页面的 ComboBox 和 CheckBox
- 验证下拉选择和勾选功能
- 浅色/深色主题验证
**回滚方法：** Git 回滚 FluentTheme.xaml

---

### Task 1.6：替换动作编辑器调色板图标（风格 A）

**目标：** 将 5 个动作类型图标从字体图标替换为风格 A 线性 Geometry
**涉及文件：**
- `ActionEditorView.xaml` — 修改调色板模板中的 TextBlock
- `ActionEditorViewModel.cs` — 修改 Palette 初始化（构造函数 + OnCultureChanged）

**具体步骤：**
- [ ] 1. 修改 `ActionPaletteItem` 记录：将 `string Glyph` 改为 `string GlyphGeometryKey`
- [ ] 2. 修改 `ActionEditorViewModel` 构造函数中 5 个调色板项的初始化
- [ ] 3. 修改 `OnCultureChanged` 方法中 5 个调色板项的重建
- [ ] 4. 修改 `ActionEditorView.xaml` 中调色板模板的 TextBlock 为 Path

**验证方式：** 5 个动作类型图标正确显示，拖拽添加功能正常
**是否影响公共样式：** 否
**是否影响主题：** 否
**是否影响打包：** 否
**是否需要人工审核：** 是 — 确认 ActionPaletteItem 模型修改不影响其他引用
**推荐测试方法：** 添加 5 种类型的动作验证图标和功能
**回滚方法：** Git 回滚相关文件

---

### Task 1.7：替换定时任务和录制页图标（风格 A + 风格 C）

**目标：** 替换剩余的字体图标引用（定时任务=风格 A，录制=风格 C 填充）
**涉及文件：**
- `SchedulePageView.xaml` — 修改新建任务按钮图标
- `RecordingStatusWindow.xaml` — 修改录制状态图标

**具体步骤：**
- [ ] 1. SchedulePageView 新建按钮：`TextBlock → Path Data={StaticResource Icon.Command.Add}`
- [ ] 2. RecordingStatusWindow 录制图标：`TextBlock → Path Data={StaticResource Icon.Recording.Start}`

**验证方式：** 图标正确显示，功能正常
**是否影响公共样式：** 否
**是否影响主题：** 否
**是否影响打包：** 否
**是否需要人工审核：** 否
**推荐测试方法：** 打开定时任务页和录制功能验证
**回滚方法：** Git 回滚相关文件

---

## 阶段二：统一核心功能图标

**目标：** 替换 PNG 状态图标为 Geometry，统一样式

### Task 2.1：替换 PNG 状态图标（风格 C 填充）

**目标：** 将 5 个 PNG 状态图标替换为风格 C 填充 WPF Geometry
**涉及文件：**
- `Themes/IconGeometries.xaml` — 确认已定义 5 个状态图标 Geometry
- 引用这些 PNG 的 XAML 文件（需扫描确认）
- `AutoFlow.App.csproj` — 移除 PNG 的 Resource 引用

**具体步骤：**
- [ ] 1. 确认 `IconGeometries.xaml` 中已定义 Icon.State.Running、Paused、Success、Error、Waiting
- [ ] 2. 扫描项目中引用 status/*.png 的位置
- [ ] 3. 将 Image 引用替换为 Path + Geometry
- [ ] 4. 从 csproj 中移除 PNG 的 Resource 引用（暂不删除文件）

**验证方式：** 状态图标在浅色/深色主题下正确显示
**是否影响公共样式：** 否
**是否影响主题：** 否
**是否影响打包：** 是 — 移除 PNG 资源引用
**是否需要人工审核：** 是 — 确认没有其他地方引用这些 PNG
**推荐测试方法：** 执行预设验证各种状态图标显示
**回滚方法：** 恢复 csproj 中的 Resource 引用

---

### Task 2.2：替换空状态插画

**目标：** 将 empty-state.png 替换为各页面专属的 SVG 插画
**涉及文件：**
- `Themes/Illustrations.xaml` — 新建，定义插画资源
- `PresetLibraryView.xaml` — 修改 Image 引用
- `SchedulePageView.xaml` — 修改 Image 引用
- `LogBrowserView.xaml` — 修改 Image 引用
- `App.xaml` — 添加 Illustrations.xaml 引用
- `AutoFlow.App.csproj` — 更新资源引用

**具体步骤：**
- [ ] 1. 创建 SVG 插画文件（Empty-Presets.svg、Empty-Schedules.svg、Empty-Logs.svg）
- [ ] 2. 将 SVG 转换为 WPF 可用格式（DrawingImage 或直接使用 SVG 库）
- [ ] 3. 创建 `Illustrations.xaml` 定义插画资源
- [ ] 4. 修改 3 个页面的 Image 引用
- [ ] 5. 更新 csproj 资源引用

**验证方式：** 3 个页面的空状态插画各自显示正确
**是否影响公共样式：** 否
**是否影响主题：** 否
**是否影响打包：** 是 — 新增 SVG 资源
**是否需要人工审核：** 是 — 确认插画风格一致
**推荐测试方法：** 清空预设/定时任务/日志后查看空状态
**回滚方法：** 恢复原始 Image 引用

---

## 阶段三：统一辅助界面

**目标：** 确保所有辅助界面（日志、设置、对话框、状态提示、托盘菜单）的图标一致

### Task 3.1：检查并统一设置页图标

**目标：** 确认设置页无字体图标引用
**涉及文件：**
- `SettingsPageView.xaml` — 扫描确认

**具体步骤：**
- [ ] 1. 扫描 SettingsPageView.xaml 确认无 Segoe Fluent Icons 引用
- [ ] 2. 如有引用，替换为 Geometry

**验证方式：** 设置页所有图标正常显示
**是否影响公共样式：** 否
**是否影响主题：** 否
**是否影响打包：** 否
**是否需要人工审核：** 否
**推荐测试方法：** 打开设置页逐项检查
**回滚方法：** Git 回滚

---

### Task 3.2：统一托盘服务图标加载

**目标：** 确保托盘图标在所有发布模式下可靠加载
**涉及文件：**
- `NotifyIconTrayService.cs` — 修改图标加载逻辑
- `AutoFlow.App.csproj` — 确认 tray.ico 的 Content 引用正确

**具体步骤：**
- [ ] 1. 验证 SingleFile 发布模式下 tray.ico 的加载路径
- [ ] 2. 如需要，修改加载逻辑以支持 SingleFile 模式（使用嵌入资源而非文件路径）
- [ ] 3. 添加品牌图标替换 SystemIcons.Application 回退

**验证方式：**
- 普通发布模式下托盘图标正常
- SingleFile 发布模式下托盘图标正常
- 干净系统解压后直接运行托盘图标正常

**是否影响公共样式：** 否
**是否影响主题：** 否
**是否影响打包：** 可能 — 需要调整资源嵌入方式
**是否需要人工审核：** 是 — 确认 SingleFile 加载逻辑
**推荐测试方法：** SingleFile 发布后在干净系统测试
**回滚方法：** Git 回滚 NotifyIconTrayService.cs

---

## 阶段四：补充品牌资源

**目标：** 替换应用主图标和托盘图标为新设计

### Task 4.1：替换应用主图标

**目标：** 使用新设计的 Actorym.ico 替换现有 app.ico
**涉及文件：**
- `Resources/app.ico` — 替换文件
- `Resources/tray.ico` — 替换文件（或使用新设计的托盘图标）
- `AutoFlow.App.csproj` — 如文件名变更需更新引用
- `MainWindow.xaml` — 如文件名变更需更新 Icon 和 Source 路径

**具体步骤：**
- [ ] 1. 使用 AI 生成或设计新的 Actorym 主图标
- [ ] 2. 导出为 ICO 格式（包含 16-256px 所有尺寸）
- [ ] 3. 替换 Resources/app.ico
- [ ] 4. 设计托盘状态图标（Idle/Running/Paused/Error）
- [ ] 5. 替换 Resources/tray.ico（或添加新的托盘图标文件）
- [ ] 6. 修改 NotifyIconTrayService 支持状态切换

**验证方式：**
- 窗口标题栏图标正确显示
- 任务栏图标正确显示
- 文件管理器中 EXE 图标正确显示
- 系统托盘图标正确显示
- 浅色/深色任务栏中都清晰

**是否影响公共样式：** 否
**是否影响主题：** 否
**是否影响打包：** 是 — 替换 ICO 文件
**是否需要人工审核：** 是 — 图标设计方向需确认
**推荐测试方法：**
- Windows 10/11 干净系统验证
- 文件管理器、任务栏、系统托盘分别验证
- 普通发布和 SingleFile 发布分别验证
**回滚方法：** 恢复原始 ICO 文件

---

## 五、风险评估与测试矩阵

### 5.1 测试环境

| 环境 | 用途 |
|------|------|
| Windows 10 x64 干净系统 | 验证无方框 |
| Windows 11 x64 干净系统 | 验证无方框 |
| 开发电脑 | 验证功能不变 |

### 5.2 显示缩放测试

| 缩放 | 重点检查 |
|------|----------|
| 100% | 基准显示 |
| 125% | 图标是否模糊 |
| 150% | 图标是否模糊 |
| 200% | 图标是否清晰 |

### 5.3 发布模式测试

| 模式 | 重点检查 |
|------|----------|
| Debug | 功能正常 |
| Release | 功能正常 |
| 普通多文件发布 | 资源文件存在 |
| SingleFile 发布 | 所有资源嵌入正确 |
| ZIP 解压直接运行 | 无缺失文件 |

### 5.4 主题测试

| 主题 | 重点检查 |
|------|----------|
| 浅色模式 | 图标颜色可见 |
| 深色模式 | 图标颜色可见（无黑色图标看不见的问题） |
| 系统主题切换 | 动态切换后图标颜色跟随 |
| 高对比度 | 图标可识别 |

### 5.5 功能回归测试

| 功能 | 测试方法 |
|------|----------|
| 窗口控制 | 最小化/最大化/还原/关闭 |
| 导航切换 | 4 个页面切换 |
| 导航折叠 | 折叠/展开 |
| 预设管理 | 新建/编辑/运行/删除/导入/导出 |
| 动作编辑器 | 添加 5 种类型动作 |
| 录制功能 | 开始/停止录制 |
| 定时任务 | 新建/编辑/删除任务 |
| 日志浏览 | 查看/删除日志 |
| 设置保存 | 修改并保存设置 |
| 托盘菜单 | 打开/暂停/恢复/停止/退出 |
| 快捷键 | 所有已配置快捷键 |
| 窗口目标选择 | 选择窗口功能 |

---

## 六、修改前后对比指标

| 指标 | 修改前 | 修改后 |
|------|--------|--------|
| Segoe Fluent Icons 引用数 | 16 | 0 |
| C# 中的 Unicode 图标字符 | 12 | 0 |
| P0 风险项 | 16 | 0 |
| 依赖系统字体的图标 | 16 | 0 |
| WPF Geometry 图标 | 0 | ~25 |
| PNG 状态图标 | 5 | 0（或保留为备选） |
| 空状态插画（复用） | 1 张复用于 3 处 | 3 张专属 |
| 主题色适配图标 | 0 | ~25 |
