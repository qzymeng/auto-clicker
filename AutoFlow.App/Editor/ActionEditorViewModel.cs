using System.Collections.ObjectModel;
using System.Windows.Input;
using AutoFlow.App.ViewModels;
using AutoFlow.App.WindowTargets;
using AutoFlow.App.Editor.Visualization;
using AutoFlow.Core.Automation.Models;
using AutoFlow.Core.Automation.Validation;
using AutoFlow.Core.Input;
using AutoFlow.Core.Localization;
using AutoFlow.Core.Displays;
using AutoFlow.Core.Windows;
using AutomationMouseAction = AutoFlow.Core.Automation.Models.MouseAction;

namespace AutoFlow.App.Editor;

public sealed class ActionEditorViewModel : ObservableObject
{
    private readonly ILocalizationService _localizationService;
    private readonly ICoordinatePickerService? _coordinatePickerService;
    private readonly IWindowTargetPickerService? _windowTargetPickerService;
    private readonly IActionCoordinateVisualizationService? _coordinateVisualizationService;
    private readonly IDisplayMonitorService? _displayMonitorService;
    private readonly AutomationPresetValidator _validator = new();
    private readonly Dictionary<EditorActionKind, int> _nextActionNumbers = [];
    private readonly RelayCommand _deleteCommand;
    private readonly RelayCommand _moveUpCommand;
    private readonly RelayCommand _moveDownCommand;
    private int _nextRecordedGroupNumber;
    private ActionEditorItemViewModel? _selectedItem;
    private bool _hasValidationErrors;
    private bool _isDirty;
    private bool _showsRootDropPreview;
    private string _presetDescription;
    private string _presetName;
    private string _validationStatus = string.Empty;
    private string _windowTargetStatus = string.Empty;

    public ActionEditorViewModel(
        ILocalizationService localizationService,
        AutomationPreset preset,
        ICoordinatePickerService? coordinatePickerService = null,
        IWindowTargetPickerService? windowTargetPickerService = null,
        IDisplayMonitorService? displayMonitorService = null,
        IWindowCatalogService? windowCatalogService = null,
        IActionCoordinateVisualizationService? coordinateVisualizationService = null)
    {
        _localizationService = localizationService
            ?? throw new ArgumentNullException(nameof(localizationService));
        Preset = preset ?? throw new ArgumentNullException(nameof(preset));
        _coordinatePickerService = coordinatePickerService is not null &&
            displayMonitorService is not null &&
            windowCatalogService is not null
            ? new PresetCoordinatePickerService(
                coordinatePickerService,
                preset,
                displayMonitorService,
                windowCatalogService)
            : coordinatePickerService;
        _windowTargetPickerService = windowTargetPickerService;
        _coordinateVisualizationService = coordinateVisualizationService;
        _displayMonitorService = displayMonitorService;
        _presetName = preset.Name;
        _presetDescription = preset.Description ?? string.Empty;

        WindowTitle = Get("EditorWindowTitle");
        Heading = Get("EditorHeading");
        Description = Get("EditorDescription");
        PaletteHeading = Get("EditorPaletteHeading");
        ActionListHeading = Get("EditorActionListHeading");
        PropertiesHeading = Get("EditorPropertiesHeading");
        NoSelectionText = Get("EditorNoSelectionText");
        DeleteButtonText = Get("EditorDeleteButton");
        MoveUpButtonText = Get("EditorMoveUpButton");
        MoveDownButtonText = Get("EditorMoveDownButton");
        DragHint = Get("EditorDragHint");
        CommonPropertiesHeading = Get("EditorCommonPropertiesHeading");
        NameLabel = Get("EditorNameLabel");
        EnabledLabel = Get("EditorEnabledLabel");
        BeforeWaitHeading = Get("EditorBeforeWaitHeading");
        AfterWaitHeading = Get("EditorAfterWaitHeading");
        WaitModeLabel = Get("EditorWaitModeLabel");
        DurationLabel = Get("EditorDurationLabel");
        MinimumLabel = Get("EditorMinimumLabel");
        MaximumLabel = Get("EditorMaximumLabel");
        FailureHeading = Get("EditorFailureHeading");
        FailureModeLabel = Get("EditorFailureModeLabel");
        RetryCountLabel = Get("EditorRetryCountLabel");
        RetryIntervalLabel = Get("EditorRetryIntervalLabel");
        RetryFinalLabel = Get("EditorRetryFinalLabel");
        TypePropertiesHeading = Get("EditorTypePropertiesHeading");
        OperationLabel = Get("EditorOperationLabel");
        MouseButtonLabel = Get("EditorMouseButtonLabel");
        ClickCountLabel = Get("EditorClickCountLabel");
        WheelDeltaLabel = Get("EditorWheelDeltaLabel");
        DragDurationLabel = Get("EditorDragDurationLabel");
        MonitorLabel = Get("EditorMonitorLabel");
        XLabel = Get("EditorXLabel");
        YLabel = Get("EditorYLabel");
        RecordedWidthLabel = Get("EditorRecordedWidthLabel");
        RecordedHeightLabel = Get("EditorRecordedHeightLabel");
        DpiXLabel = Get("EditorDpiXLabel");
        DpiYLabel = Get("EditorDpiYLabel");
        EndXLabel = Get("EditorEndXLabel");
        EndYLabel = Get("EditorEndYLabel");
        KeyLabel = Get("EditorKeyLabel");
        KeyCapturePrompt = Get("EditorKeyCapturePrompt");
        UnsupportedKeyMessage = Get("EditorUnsupportedKeyMessage");
        TextLabel = Get("EditorTextLabel");
        LoopModeLabel = Get("EditorLoopModeLabel");
        LoopCountLabel = Get("EditorLoopCountLabel");
        LoopDurationLabel = Get("EditorLoopDurationLabel");
        ValidationHeading = Get("EditorValidationHeading");
        TargetModeLabel = Get("PresetTargetModeLabel");
        WindowTargetLabel = Get("PresetWindowTargetLabel");
        WindowSelectButtonText = Get("PresetWindowSelectButton");
        WindowTitleLabel = Get("PresetWindowTitleLabel");
        WindowTitleMatchLabel = Get("PresetWindowTitleMatchLabel");

        Palette =
        [
            new(EditorActionKind.Mouse, Get("EditorTypeMouse"), Get("EditorPaletteMouseDescription"), "\uE962"),
            new(EditorActionKind.Keyboard, Get("EditorTypeKeyboard"), Get("EditorPaletteKeyboardDescription"), "\uE765"),
            new(EditorActionKind.TextInput, Get("EditorTypeTextInput"), Get("EditorPaletteTextDescription"), "\uE8D2"),
            new(EditorActionKind.Delay, Get("EditorTypeDelay"), Get("EditorPaletteDelayDescription"), "\uE823"),
            new(EditorActionKind.Group, Get("EditorTypeGroup"), Get("EditorPaletteGroupDescription"), "\uE8B7")
        ];

        MouseOperations = CreateOptions<MouseOperation>("EditorMouseOperation");
        MouseButtons = CreateOptions<AutomationMouseButton>("EditorMouseButton");
        KeyboardOperations = CreateOptions<KeyboardOperation>("EditorKeyboardOperation");
        VirtualKeys = Enum.GetValues<VirtualKey>()
            .Select(value => new EditorOption<VirtualKey>(value, value.ToString()))
            .ToArray();
        WaitModes = CreateOptions<WaitMode>("EditorWaitMode");
        FailureModes = CreateOptions<FailureMode>("EditorFailureMode");
        RetryFailureBehaviors = CreateOptions<RetryFailureBehavior>("EditorRetryFailure");
        LoopModes = CreateOptions<LoopMode>("EditorLoopMode");
        TargetModes = CreateOptions<TargetMode>("PresetTargetMode");
        WindowTitleMatchModes = CreateOptions<WindowTitleMatchMode>("PresetWindowTitleMatch");

        AddActionCommand = new RelayCommand<EditorActionKind>(AddAction);
        _deleteCommand = new RelayCommand(
            () => DeleteSelected(),
            () => SelectedItem is not null);
        _moveUpCommand = new RelayCommand(
            () => MoveSelected(-1),
            () => CanMoveSelected(-1));
        _moveDownCommand = new RelayCommand(
            () => MoveSelected(1),
            () => CanMoveSelected(1));
        DeleteCommand = _deleteCommand;
        MoveUpCommand = _moveUpCommand;
        MoveDownCommand = _moveDownCommand;
        SelectWindowCommand = new AsyncRelayCommand(
            SelectWindowAsync,
            () => _windowTargetPickerService is not null);

        foreach (var action in preset.Actions)
        {
            Actions.Add(CreateItem(action, parent: null));
        }

        InitializeNameCounters();
        InitializeRecordedGroupCounter();
        RefreshPositions();
        SelectedItem = Actions.FirstOrDefault();
        RefreshValidation();
    }

    public AutomationPreset Preset { get; }

    public ObservableCollection<ActionEditorItemViewModel> Actions { get; } = [];

    public ObservableCollection<string> ValidationMessages { get; } = [];

    public IReadOnlyList<ActionPaletteItem> Palette { get; }

    public IReadOnlyList<EditorOption<MouseOperation>> MouseOperations { get; }

    public IReadOnlyList<EditorOption<AutomationMouseButton>> MouseButtons { get; }

    public IReadOnlyList<EditorOption<KeyboardOperation>> KeyboardOperations { get; }

    public IReadOnlyList<EditorOption<VirtualKey>> VirtualKeys { get; }

    public IReadOnlyList<EditorOption<WaitMode>> WaitModes { get; }

    public IReadOnlyList<EditorOption<FailureMode>> FailureModes { get; }

    public IReadOnlyList<EditorOption<RetryFailureBehavior>> RetryFailureBehaviors { get; }

    public IReadOnlyList<EditorOption<LoopMode>> LoopModes { get; }

    public IReadOnlyList<EditorOption<TargetMode>> TargetModes { get; }

    public IReadOnlyList<EditorOption<WindowTitleMatchMode>> WindowTitleMatchModes { get; }

    public ICommand AddActionCommand { get; }

    public ICommand DeleteCommand { get; }

    public ICommand MoveUpCommand { get; }

    public ICommand MoveDownCommand { get; }

    public ICommand SelectWindowCommand { get; }

    public string WindowTitle { get; }

    public string Heading { get; }

    public string Description { get; }

    public string PaletteHeading { get; }

    public string ActionListHeading { get; }

    public string PropertiesHeading { get; }

    public string NoSelectionText { get; }

    public string DeleteButtonText { get; }

    public string MoveUpButtonText { get; }

    public string MoveDownButtonText { get; }

    public string DragHint { get; }

    public string CommonPropertiesHeading { get; }

    public string NameLabel { get; }

    public string EnabledLabel { get; }

    public string BeforeWaitHeading { get; }

    public string AfterWaitHeading { get; }

    public string WaitModeLabel { get; }

    public string DurationLabel { get; }

    public string MinimumLabel { get; }

    public string MaximumLabel { get; }

    public string FailureHeading { get; }

    public string FailureModeLabel { get; }

    public string RetryCountLabel { get; }

    public string RetryIntervalLabel { get; }

    public string RetryFinalLabel { get; }

    public string TypePropertiesHeading { get; }

    public string OperationLabel { get; }

    public string MouseButtonLabel { get; }

    public string ClickCountLabel { get; }

    public string WheelDeltaLabel { get; }

    public string DragDurationLabel { get; }

    public string MonitorLabel { get; }

    public string XLabel { get; }

    public string YLabel { get; }

    public string RecordedWidthLabel { get; }

    public string RecordedHeightLabel { get; }

    public string DpiXLabel { get; }

    public string DpiYLabel { get; }

    public string EndXLabel { get; }

    public string EndYLabel { get; }

    public string KeyLabel { get; }

    public string KeyCapturePrompt { get; }

    public string UnsupportedKeyMessage { get; }

    public string TextLabel { get; }

    public string LoopModeLabel { get; }

    public string LoopCountLabel { get; }

    public string LoopDurationLabel { get; }

    public string ValidationHeading { get; }

    public string TargetModeLabel { get; }

    public string WindowTargetLabel { get; }

    public string WindowSelectButtonText { get; }

    public string WindowTitleLabel { get; }

    public string WindowTitleMatchLabel { get; }

    public bool HasSelection => SelectedItem is not null;

    public bool HasValidationMessages => ValidationMessages.Count > 0;

    public string PresetName
    {
        get => _presetName;
        set
        {
            if (!SetProperty(ref _presetName, value))
            {
                return;
            }

            Preset.Name = value;
            MarkDirty();
            RefreshValidation();
        }
    }

    public string PresetDescription
    {
        get => _presetDescription;
        set
        {
            if (!SetProperty(ref _presetDescription, value))
            {
                return;
            }

            Preset.Description = string.IsNullOrWhiteSpace(value) ? null : value;
            MarkDirty();
        }
    }

    public TargetMode TargetMode
    {
        get => Preset.TargetMode;
        set
        {
            if (Preset.TargetMode == value)
            {
                return;
            }

            Preset.TargetMode = value;
            if (value == TargetMode.GlobalScreen)
            {
                Preset.WindowTarget = null;
            }

            OnPropertyChanged();
            OnPropertyChanged(nameof(UsesWindowTarget));
            OnPropertyChanged(nameof(WindowTargetSummary));
            OnPropertyChanged(nameof(TargetWindowTitle));
            OnPropertyChanged(nameof(WindowTitleMatchMode));
            MarkDirty();
            RefreshValidation();
        }
    }

    public bool UsesWindowTarget => TargetMode != TargetMode.GlobalScreen;

    public string WindowTargetSummary => Preset.WindowTarget is null
        ? Get("PresetWindowNotSelected")
        : string.Format(
            System.Globalization.CultureInfo.CurrentCulture,
            Get("PresetWindowSummaryFormat"),
            Preset.WindowTarget.ProcessName,
            Preset.WindowTarget.WindowClassName);

    public string TargetWindowTitle
    {
        get => Preset.WindowTarget?.WindowTitle ?? string.Empty;
        set
        {
            if (Preset.WindowTarget is null || Preset.WindowTarget.WindowTitle == value)
            {
                return;
            }

            Preset.WindowTarget.WindowTitle = value;
            OnPropertyChanged();
            MarkDirty();
            RefreshValidation();
        }
    }

    public WindowTitleMatchMode WindowTitleMatchMode
    {
        get => Preset.WindowTarget?.TitleMatchMode ?? WindowTitleMatchMode.Ignore;
        set
        {
            if (Preset.WindowTarget is null || Preset.WindowTarget.TitleMatchMode == value)
            {
                return;
            }

            Preset.WindowTarget.TitleMatchMode = value;
            OnPropertyChanged();
            MarkDirty();
            RefreshValidation();
        }
    }

    public string WindowTargetStatus
    {
        get => _windowTargetStatus;
        private set => SetProperty(ref _windowTargetStatus, value);
    }

    public bool IsDirty
    {
        get => _isDirty;
        private set => SetProperty(ref _isDirty, value);
    }

    public bool HasValidationErrors
    {
        get => _hasValidationErrors;
        private set => SetProperty(ref _hasValidationErrors, value);
    }

    public bool ShowsRootDropPreview
    {
        get => _showsRootDropPreview;
        private set => SetProperty(ref _showsRootDropPreview, value);
    }

    public string ValidationStatus
    {
        get => _validationStatus;
        private set => SetProperty(ref _validationStatus, value);
    }

    public ActionEditorItemViewModel? SelectedItem
    {
        get => _selectedItem;
        set
        {
            if (ReferenceEquals(_selectedItem, value))
            {
                return;
            }

            _selectedItem?.SetSelectedFromOwner(false);
            _selectedItem = value;
            _selectedItem?.SetSelectedFromOwner(true);
            OnPropertyChanged();
            OnPropertyChanged(nameof(HasSelection));
            RefreshCommandStates();
        }
    }

    public void MarkSaved()
    {
        IsDirty = false;
    }

    private async Task SelectWindowAsync()
    {
        if (_windowTargetPickerService is null)
        {
            return;
        }

        try
        {
            var window = await _windowTargetPickerService.PickAsync();
            if (window is null)
            {
                return;
            }

            Preset.WindowTarget = new WindowTargetDefinition
            {
                ExecutablePath = window.ExecutablePath,
                ProcessName = window.ProcessName,
                WindowClassName = window.ClassName,
                WindowTitle = window.Title,
                TitleMatchMode = WindowTitleMatchMode.Ignore
            };
            WindowTargetStatus = Get("PresetWindowSelectedStatus");
            OnPropertyChanged(nameof(WindowTargetSummary));
            OnPropertyChanged(nameof(TargetWindowTitle));
            OnPropertyChanged(nameof(WindowTitleMatchMode));
            MarkDirty();
            RefreshValidation();
        }
        catch (Exception exception)
        {
            WindowTargetStatus = string.Format(
                System.Globalization.CultureInfo.CurrentCulture,
                Get("PresetWindowSelectionFailedFormat"),
                exception.Message);
        }
    }

    public void MarkUnsaved()
    {
        MarkDirty();
    }

    public int AppendRecordedActions(IReadOnlyList<AutomationAction> actions)
    {
        ArgumentNullException.ThrowIfNull(actions);

        if (actions.Count == 0)
        {
            return 0;
        }

        foreach (var action in actions)
        {
            ArgumentNullException.ThrowIfNull(action);
        }

        var group = new ActionGroup
        {
            Name = $"{Get("RecordingActionGroupBaseName")} {_nextRecordedGroupNumber++}",
            Source = ActionSource.Recording,
            Actions = actions.ToList()
        };
        var item = CreateItem(group, parent: null);
        Actions.Add(item);

        InitializeNameCounters();
        SyncRootModels();
        SelectedItem = item;
        RefreshValidation();
        return actions.Count;
    }

    public void AddAction(EditorActionKind kind)
    {
        var action = CreateDefaultAction(kind);
        var item = CreateItem(action, parent: null);

        if (kind != EditorActionKind.Group && SelectedItem is ActionGroupEditorItemViewModel group)
        {
            AddToGroup(group, item, group.Children.Count);
        }
        else if (kind != EditorActionKind.Group && SelectedItem?.Parent is ActionGroupEditorItemViewModel parent)
        {
            AddToGroup(parent, item, parent.Children.IndexOf(SelectedItem) + 1);
        }
        else
        {
            var selectedRoot = SelectedItem?.Parent ?? SelectedItem;
            var index = selectedRoot is null ? Actions.Count : Actions.IndexOf(selectedRoot) + 1;
            item.Parent = null;
            Actions.Insert(index, item);
            SyncRootModels();
        }

        SelectedItem = item;
        RefreshValidation();
    }

    public bool DeleteSelected()
    {
        var item = SelectedItem;

        if (item is null)
        {
            return false;
        }

        var owner = GetOwner(item);
        var index = owner.IndexOf(item);
        owner.RemoveAt(index);
        SyncOwner(item.Parent);

        ActionEditorItemViewModel? nextSelection = null;

        if (owner.Count > 0)
        {
            nextSelection = owner[Math.Min(index, owner.Count - 1)];
        }
        else if (item.Parent is not null)
        {
            nextSelection = item.Parent;
        }

        SelectedItem = nextSelection;
        RefreshValidation();
        return true;
    }

    public bool MoveSelected(int offset)
    {
        if (!CanMoveSelected(offset) || SelectedItem is null)
        {
            return false;
        }

        var owner = GetOwner(SelectedItem);
        var currentIndex = owner.IndexOf(SelectedItem);
        owner.Move(currentIndex, currentIndex + offset);
        SyncOwner(SelectedItem.Parent);
        RefreshCommandStates();
        RefreshValidation();
        return true;
    }

    public bool MoveAction(
        ActionEditorItemViewModel source,
        ActionEditorItemViewModel target)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(target);

        if (!CanMoveAction(source, target))
        {
            return false;
        }

        if (target is ActionGroupEditorItemViewModel targetGroup)
        {
            var oldParent = source.Parent;
            GetOwner(source).Remove(source);
            SyncOwner(oldParent);
            source.Parent = targetGroup;
            targetGroup.Children.Add(source);
            SyncOwner(targetGroup);
            SelectedItem = source;
            RefreshValidation();
            return true;
        }

        var sourceParent = source.Parent;
        GetOwner(source).Remove(source);
        SyncOwner(sourceParent);

        var targetOwner = GetOwner(target);
        var targetIndex = targetOwner.IndexOf(target);
        source.Parent = target.Parent;
        targetOwner.Insert(targetIndex, source);
        SyncOwner(source.Parent);
        SelectedItem = source;
        RefreshValidation();
        return true;
    }

    public bool CanMoveAction(
        ActionEditorItemViewModel source,
        ActionEditorItemViewModel? target)
    {
        ArgumentNullException.ThrowIfNull(source);

        if (ReferenceEquals(source, target))
        {
            return false;
        }

        if (target is null)
        {
            return true;
        }

        if (target.IsGroup)
        {
            return !source.IsGroup;
        }

        return !source.IsGroup || target.Parent is null;
    }

    public bool UpdateDragPreview(
        ActionEditorItemViewModel source,
        ActionEditorItemViewModel? target)
    {
        ClearDragPreview();
        source.IsDragging = true;

        if (!CanMoveAction(source, target))
        {
            return false;
        }

        if (target is null)
        {
            ShowsRootDropPreview = true;
        }
        else
        {
            target.DropPreview = target.IsGroup
                ? DropPreviewKind.Inside
                : DropPreviewKind.Before;
        }

        return true;
    }

    public void ClearDragPreview()
    {
        foreach (var item in EnumerateEditorItems())
        {
            item.IsDragging = false;
            item.DropPreview = DropPreviewKind.None;
        }

        ShowsRootDropPreview = false;
    }

    public bool MoveActionToRootEnd(ActionEditorItemViewModel source)
    {
        ArgumentNullException.ThrowIfNull(source);

        if (source.Parent is null && Actions.LastOrDefault() == source)
        {
            return false;
        }

        var oldParent = source.Parent;
        GetOwner(source).Remove(source);
        SyncOwner(oldParent);
        source.Parent = null;
        Actions.Add(source);
        SyncRootModels();
        SelectedItem = source;
        RefreshValidation();
        return true;
    }

    private bool CanMoveSelected(int offset)
    {
        if (SelectedItem is null)
        {
            return false;
        }

        var owner = GetOwner(SelectedItem);
        var newIndex = owner.IndexOf(SelectedItem) + offset;
        return newIndex >= 0 && newIndex < owner.Count;
    }

    private IEnumerable<ActionEditorItemViewModel> EnumerateEditorItems()
    {
        foreach (var item in Actions)
        {
            yield return item;

            foreach (var child in item.Children)
            {
                yield return child;
            }
        }
    }

    private ActionEditorItemViewModel CreateItem(
        AutomationAction action,
        ActionEditorItemViewModel? parent)
    {
        ActionEditorItemViewModel item = action switch
        {
            AutomationMouseAction mouse => new MouseActionEditorItemViewModel(
                mouse,
                _localizationService,
                _coordinatePickerService,
                Preset,
                _coordinateVisualizationService),
            KeyboardAction keyboard => new KeyboardActionEditorItemViewModel(keyboard, _localizationService),
            TextInputAction text => new TextInputActionEditorItemViewModel(text, _localizationService),
            DelayAction delay => new DelayActionEditorItemViewModel(delay, _localizationService),
            ActionGroup group => new ActionGroupEditorItemViewModel(group, _localizationService),
            _ => throw new InvalidOperationException($"不支持的编辑器动作模型：{action.GetType().Name}。")
        };

        item.Parent = parent;
        item.ModelChanged += OnItemModelChanged;
        item.SelectionRequested += OnItemSelectionRequested;

        if (action is ActionGroup groupAction)
        {
            foreach (var childAction in groupAction.Actions)
            {
                item.Children.Add(CreateItem(childAction, item));
            }
        }

        return item;
    }

    private AutomationAction CreateDefaultAction(EditorActionKind kind)
    {
        var name = CreateNumberedDefaultName(kind);

        return kind switch
        {
            EditorActionKind.Mouse => new AutomationMouseAction
            {
                Name = name,
                Source = ActionSource.Manual,
                Operation = MouseOperation.Click,
                Target = MouseActionEditorItemViewModel.CreateDefaultTarget()
            },
            EditorActionKind.Keyboard => new KeyboardAction
            {
                Name = name,
                Source = ActionSource.Manual,
                Operation = KeyboardOperation.KeyDown,
                Key = VirtualKey.A
            },
            EditorActionKind.TextInput => new TextInputAction
            {
                Name = name,
                Source = ActionSource.Manual,
                Text = Get("EditorDefaultTextContent")
            },
            EditorActionKind.Delay => new DelayAction
            {
                Name = name,
                Source = ActionSource.Manual,
                DurationMs = 1000
            },
            EditorActionKind.Group => new ActionGroup
            {
                Name = name,
                Source = ActionSource.Manual
            },
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null)
        };
    }

    private void InitializeNameCounters()
    {
        foreach (var kind in Enum.GetValues<EditorActionKind>())
        {
            var baseName = GetDefaultBaseName(kind);
            var sameKindActions = EnumerateActions(Preset.Actions)
                .Where(action => GetEditorKind(action) == kind)
                .ToList();
            var maximumNumber = sameKindActions
                .Select(action => TryReadNameNumber(action.Name, baseName))
                .DefaultIfEmpty(0)
                .Max();
            _nextActionNumbers[kind] = Math.Max(maximumNumber, sameKindActions.Count) + 1;
        }
    }

    private void InitializeRecordedGroupCounter()
    {
        var baseName = Get("RecordingActionGroupBaseName");
        _nextRecordedGroupNumber = EnumerateActions(Preset.Actions)
            .OfType<ActionGroup>()
            .Select(action => TryReadNameNumber(action.Name, baseName))
            .DefaultIfEmpty(0)
            .Max() + 1;
    }

    private string CreateNumberedDefaultName(EditorActionKind kind)
    {
        var number = _nextActionNumbers[kind];
        _nextActionNumbers[kind] = number + 1;
        return $"{GetDefaultBaseName(kind)} {number}";
    }

    private string GetDefaultBaseName(EditorActionKind kind)
    {
        return kind switch
        {
            EditorActionKind.Mouse => Get("EditorDefaultMouseActionName"),
            EditorActionKind.Keyboard => Get("EditorDefaultKeyboardActionName"),
            EditorActionKind.TextInput => Get("EditorDefaultTextActionName"),
            EditorActionKind.Delay => Get("EditorDefaultDelayActionName"),
            EditorActionKind.Group => Get("EditorDefaultGroupName"),
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null)
        };
    }

    private static IEnumerable<AutomationAction> EnumerateActions(
        IEnumerable<AutomationAction> actions)
    {
        foreach (var action in actions)
        {
            yield return action;

            if (action is ActionGroup group)
            {
                foreach (var child in group.Actions)
                {
                    yield return child;
                }
            }
        }
    }

    private static EditorActionKind GetEditorKind(AutomationAction action)
    {
        return action switch
        {
            AutomationMouseAction => EditorActionKind.Mouse,
            KeyboardAction => EditorActionKind.Keyboard,
            TextInputAction => EditorActionKind.TextInput,
            DelayAction => EditorActionKind.Delay,
            ActionGroup => EditorActionKind.Group,
            _ => throw new InvalidOperationException($"不支持的编辑器动作模型：{action.GetType().Name}。")
        };
    }

    private static int TryReadNameNumber(string name, string baseName)
    {
        var prefix = $"{baseName} ";

        return name.StartsWith(prefix, StringComparison.CurrentCulture) &&
            int.TryParse(
                name[prefix.Length..],
                System.Globalization.NumberStyles.None,
                System.Globalization.CultureInfo.CurrentCulture,
                out var number) &&
            number > 0
                ? number
                : 0;
    }

    private void AddToGroup(
        ActionGroupEditorItemViewModel group,
        ActionEditorItemViewModel item,
        int index)
    {
        item.Parent = group;
        group.Children.Insert(index, item);
        SyncOwner(group);
    }

    private ObservableCollection<ActionEditorItemViewModel> GetOwner(
        ActionEditorItemViewModel item)
    {
        return item.Parent?.Children ?? Actions;
    }

    private void SyncOwner(ActionEditorItemViewModel? parent)
    {
        if (parent is ActionGroupEditorItemViewModel groupItem &&
            groupItem.Action is ActionGroup group)
        {
            group.Actions = groupItem.Children.Select(item => item.Action).ToList();
            groupItem.NotifyChildrenChanged();
            RefreshPositions();
            MarkDirty();
        }
        else
        {
            SyncRootModels();
        }
    }

    private void SyncRootModels()
    {
        Preset.Actions = Actions.Select(item => item.Action).ToList();
        RefreshPositions();
        MarkDirty();
    }

    private void RefreshPositions()
    {
        for (var rootIndex = 0; rootIndex < Actions.Count; rootIndex++)
        {
            var root = Actions[rootIndex];
            root.SetPositionText((rootIndex + 1).ToString(
                System.Globalization.CultureInfo.CurrentCulture));

            for (var childIndex = 0; childIndex < root.Children.Count; childIndex++)
            {
                root.Children[childIndex].SetPositionText(
                    $"{rootIndex + 1}.{childIndex + 1}");
            }
        }
    }

    private void OnItemModelChanged(object? sender, EventArgs e)
    {
        MarkDirty();
        RefreshValidation();
    }

    private void OnItemSelectionRequested(object? sender, EventArgs e)
    {
        SelectedItem = (ActionEditorItemViewModel?)sender;
    }

    private void RefreshValidation()
    {
        var monitors = _displayMonitorService?.GetMonitors();
        var result = _validator.Validate(Preset, monitors);
        ValidationMessages.Clear();

        var items = EnumerateEditorItems().ToArray();
        var itemsById = items.ToLookup(item => item.Action.Id);
        foreach (var item in items)
        {
            item.HasValidationError = false;
        }

        foreach (var issue in result.Issues)
        {
            ValidationMessages.Add(issue.Message);
            if (issue.Severity == ValidationSeverity.Error &&
                issue.ActionId is { } actionId)
            {
                foreach (var item in itemsById[actionId])
                {
                    item.HasValidationError = true;
                    for (var parent = item.Parent; parent is not null; parent = parent.Parent)
                    {
                        parent.HasValidationError = true;
                    }
                }
            }
        }

        HasValidationErrors = result.HasErrors;
        ValidationStatus = result.Issues.Count == 0
            ? Get("EditorValidationValid")
            : string.Format(
                System.Globalization.CultureInfo.CurrentCulture,
                Get("EditorValidationIssueCountFormat"),
                result.Issues.Count);
        OnPropertyChanged(nameof(HasValidationMessages));
    }

    private void RefreshCommandStates()
    {
        _deleteCommand.RaiseCanExecuteChanged();
        _moveUpCommand.RaiseCanExecuteChanged();
        _moveDownCommand.RaiseCanExecuteChanged();
    }

    private void MarkDirty()
    {
        IsDirty = true;
    }

    private IReadOnlyList<EditorOption<T>> CreateOptions<T>(string resourcePrefix)
        where T : struct, Enum
    {
        return Enum.GetValues<T>()
            .Select(value => new EditorOption<T>(value, Get($"{resourcePrefix}{value}")))
            .ToArray();
    }

    private string Get(string resourceKey)
    {
        return _localizationService.GetString(resourceKey);
    }
}
