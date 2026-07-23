# Milestone 12 设计方案

## 目标与范围

在 Milestone 1～11C 基础上，新增三项功能并记录一项待定优化：

1. **日志浏览界面**：独立导航页，任务级摘要，可查看与删除单条。
2. **语言热切换与英文资源**：设置页下拉即时切换，完整英文 UI。
3. **预设管理增强**：搜索、排序、分类、列表内删除与确认。
4. **窗口美观与操作性优化**：待用户确认具体方案，本设计暂不展开。

不引入安装器、自动更新、联网、遥测或代码签名。

---

## 1. 日志浏览界面

### 现状

执行日志存储在 `Logs/Executions/{预设名}_{预设ID}/{时间}_{执行ID}/` 目录下，每次执行包含：
- `task.log`：人类可读文本日志
- `execution.jsonl`：结构化逐行日志
- `execution.json`：执行摘要（预设名、开始/结束时间、结果、步数等）

当前无面向用户的浏览界面，仅有自动清理机制。

### 方案 A：读取 execution.json 摘要列表（推荐）

**思路**：新增 `IExecutionLogRepository` 契约，扫描 `Logs/Executions/` 目录，读取每个子目录的 `execution.json` 返回摘要列表。日志页 ViewModel 持有摘要列表，支持按时间排序和单条删除。

**优点**：
- `execution.json` 已包含完整摘要信息，无需解析文本日志。
- 删除单条即删除整个执行目录，逻辑简单。
- 不敏感信息（预设名、时间、结果、步数）直接展示，安全。

**缺点**：
- 需要确认 `execution.json` 的字段是否满足展示需求。
- 大量执行记录时扫描目录可能较慢（可后续优化）。

**工作量**：中等。

### 方案 B：解析 execution.jsonl 逐行聚合

**思路**：读取 `execution.jsonl`，按行解析并聚合为任务级摘要。

**优点**：
- 不依赖 `execution.json` 是否存在。

**缺点**：
- 需要遍历所有行才能得到摘要，性能差。
- 逻辑复杂度高，且 `execution.json` 已经存在，没有必要。

**工作量**：较高。

### 推荐

采用 **方案 A**。`execution.json` 已是现成的摘要数据源，直接读取最简洁。

### 敏感信息过滤

日志浏览界面展示的字段仅限：
- 预设名称
- 开始时间、结束时间
- 执行结果（成功/失败/停止）
- 总动作数

**禁止展示**：真实按键内容、坐标数值、文本输入内容、错误详情中的敏感信息。

### 删除交互

点击删除按钮 → 二次确认对话框 → 删除整个执行目录（含 `task.log`、`execution.jsonl`、`execution.json`、截图）。删除不可恢复。

### 导航集成

在 `MainViewModel` 新增第 5 个导航项 `"日志"`，索引 4。新增 `IsLogBrowserVisible` 布尔属性和 `LogBrowserViewModel`。`MainWindow.xaml` 新增对应的 Grid 和 `LogBrowserView`。

---

## 2. 语言热切换与英文资源

### 现状

- `ILocalizationService` 支持 `SupportedCultureNames`，当前仅 `zh-CN`。
- 所有 ViewModel 在构造时调用 `GetString()` 一次性获取文案，存储为属性。
- 运行时切换语言后，已构造的 ViewModel 不会更新。

### 方案 A：语言变更事件 + ViewModel 重新加载文案（推荐）

**思路**：
1. `ILocalizationService` 新增 `event Action? CultureChanged` 和 `void SetCulture(string cultureName)`。
2. 设置页保存时调用 `SetCulture()`，触发事件。
3. 各 ViewModel 订阅该事件，在回调中重新调用 `GetString()` 并更新所有文案属性（触发 `PropertyChanged`）。
4. 新建 `Strings.en-US.resx`，覆盖所有现有 key。

**优点**：
- 即时生效，无需重启。
- 不需要重建 ViewModel 或导航。
- 改动集中：每个 ViewModel 新增一个 `ReloadStrings()` 方法。

**缺点**：
- 每个 ViewModel 都需要订阅事件并实现 `ReloadStrings()`，有一定重复代码。
- 需要确保所有文案属性都触发 `PropertyChanged`。

**工作量**：中等（主要工作量在翻译和每个 ViewModel 增加 `ReloadStrings()`）。

### 方案 B：使用绑定转换器实时读取

**思路**：XAML 中使用 `{localization:Localize Key="xxx"}` 标记扩展，每次渲染时从 `ILocalizationService` 读取。

**优点**：
- 无需 ViewModel 订阅事件，切换语言后 UI 自动更新。
- ViewModel 不再需要存储文案属性。

**缺点**：
- 需要实现自定义 MarkupExtension，WPF 标记扩展的动态更新支持有限。
- 对现有代码改动量大，需要重写所有文案绑定。
- 可能影响性能（每次渲染都读取资源）。

**工作量**：高。

### 推荐

采用 **方案 A**。改动可控，遵循现有模式，且 ViewModel 已经有文案属性，只需增加重新加载逻辑。

### 翻译范围

新建 `Strings.en-US.resx`，覆盖以下区域的所有 key：
- 主窗口导航与状态
- 预设列表与编辑器
- 录制相关文案
- 定时任务页面
- 设置页面（含关于/诊断）
- 日志浏览页面（新增）
- 错误对话框与确认提示
- 托盘菜单
- 系统通知

### 设置页语言切换 UI

在设置页"通用"区域新增"语言"下拉框，选项从 `ILocalizationService.SupportedCultureNames` 动态生成。保存时调用 `SetCulture()` 并触发 `CultureChanged` 事件。

---

## 3. 预设管理增强

### 现状

- 预设列表为 `ObservableCollection<PresetListItemViewModel>`，按加载顺序显示。
- 无搜索、排序、分类功能。
- 删除功能未实现。
- `PresetSummary` 包含 `Id`、`Name`、`Description`、`CreatedAt`、`UpdatedAt`。

### 搜索

**思路**：在预设列表页顶部增加搜索框，输入时实时过滤。过滤逻辑在 ViewModel 层，基于 `PresetSummary.Name` 的大小写不敏感包含匹配。

**实现**：
- `PresetWorkspaceViewModel` 新增 `SearchText` 属性。
- `RefreshAsync()` 后根据 `SearchText` 过滤 `Presets` 集合。
- 使用 `ICollectionView` 或重新生成过滤后的列表。

### 排序

**思路**：在预设列表页增加排序下拉框，支持按名称、创建时间、修改时间排序，升序/降序。

**实现**：
- `PresetWorkspaceViewModel` 新增 `SortOption` 属性（枚举：`NameAsc`、`NameDesc`、`CreatedAsc`、`CreatedDesc`、`UpdatedAsc`、`UpdatedDesc`）。
- 排序在 ViewModel 层完成，不影响 `IPresetRepository`。

### 分类

**思路**：预设增加可选的分类标签字段。分类标签存储在 `PresetSummary` 扩展中（需 Schema 升级），或独立存储为分类配置文件。

**方案 A：Schema 升级增加 category 字段（推荐）**

在预设 JSON 中增加可选 `category` 字段（Schema 5 迁移）。预设列表页左侧或顶部增加分类筛选器，显示所有已用分类 + "全部"选项。

**优点**：分类与预设绑定，导入/导出时自动携带。
**缺点**：需要 Schema 迁移。

**方案 B：独立分类配置文件**

分类映射存储在 `Config/preset-categories.json` 中，格式为 `{ presetId: "分类名" }`。

**优点**：不修改预设 Schema。
**缺点**：分类与预设分离，导入/导出时不携带，容易丢失。

**推荐**：采用方案 A，与现有 Schema 迁移机制一致。

### 删除

**思路**：预设卡片增加删除按钮（或长按菜单），点击后弹出确认对话框，确认后调用 `IPresetRepository.DeleteAsync()`。

**实现**：
- `IPresetRepository` 新增 `DeleteAsync(Guid presetId)` 方法。
- `PresetListItemViewModel` 新增 `DeleteCommand`。
- 确认对话框复用 `IPresetInteractionService` 的确认接口。

---

## 4. 窗口美观与操作性优化

待用户确认具体方案后补充设计。本设计暂不展开。

---

## 实施边界

| 层 | 变更 |
|---|---|
| Core | `ILocalizationService` 增加事件与方法；`PresetSummary` 增加 `Category` 字段；新增 `IExecutionLogRepository` 契约 |
| Storage | 实现 `IExecutionLogRepository`（读取 `execution.json`）；`IPresetRepository` 增加 `DeleteAsync`；Schema 5 迁移增加 `category` 字段 |
| Infrastructure | `ResourceLocalizationService` 实现 `SetCulture` 和事件；新建 `Strings.en-US.resx` |
| App | 新增日志浏览页（View + ViewModel）；设置页增加语言切换；预设列表增加搜索/排序/分类/删除；所有 ViewModel 增加 `ReloadStrings()` |
| Tests | 日志读取与删除、语言切换事件、预设搜索/排序/分类/删除、Schema 5 迁移 |

## 下一步

用户确认本设计后，编写实现计划（`docs/plans/2026-07-22-milestone12.md`），然后按 Task 逐步 TDD 实现。
