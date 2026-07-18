using System.Collections.ObjectModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using AutoFlow.App.ViewModels;
using AutoFlow.Core.Automation.Models;
using AutoFlow.Core.Input;
using AutoFlow.Core.Localization;
using AutoFlow.App.Editor.Visualization;
using AutomationMouseAction = AutoFlow.Core.Automation.Models.MouseAction;

namespace AutoFlow.App.Editor;

public abstract class ActionEditorItemViewModel : ObservableObject
{
    private readonly ILocalizationService _localizationService;
    private bool _isExpanded = true;
    private bool _isDragging;
    private bool _isSelected;
    private bool _hasValidationError;
    private DropPreviewKind _dropPreview;
    private ActionEditorItemViewModel? _parent;
    private string _positionText = string.Empty;

    protected ActionEditorItemViewModel(
        AutomationAction action,
        ILocalizationService localizationService)
    {
        Action = action ?? throw new ArgumentNullException(nameof(action));
        _localizationService = localizationService
            ?? throw new ArgumentNullException(nameof(localizationService));
    }

    internal event EventHandler? ModelChanged;

    internal event EventHandler? SelectionRequested;

    public AutomationAction Action { get; }

    public ObservableCollection<ActionEditorItemViewModel> Children { get; } = [];

    public ActionEditorItemViewModel? Parent
    {
        get => _parent;
        internal set => SetProperty(ref _parent, value);
    }

    public bool IsGroup => Action is ActionGroup;

    public string PositionText
    {
        get => _positionText;
        private set => SetProperty(ref _positionText, value);
    }

    public bool IsDragging
    {
        get => _isDragging;
        internal set => SetProperty(ref _isDragging, value);
    }

    public DropPreviewKind DropPreview
    {
        get => _dropPreview;
        internal set => SetProperty(ref _dropPreview, value);
    }

    public bool IsExpanded
    {
        get => _isExpanded;
        set => SetProperty(ref _isExpanded, value);
    }

    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (!SetProperty(ref _isSelected, value) || !value)
            {
                return;
            }

            SelectionRequested?.Invoke(this, EventArgs.Empty);
        }
    }

    public bool HasValidationError
    {
        get => _hasValidationError;
        internal set => SetProperty(ref _hasValidationError, value);
    }

    public string Name
    {
        get => Action.Name;
        set => SetActionValue(
            Action.Name,
            value,
            newValue => Action.Name = newValue,
            affectsSummary: true);
    }

    public bool IsEnabled
    {
        get => Action.IsEnabled;
        set => SetActionValue(
            Action.IsEnabled,
            value,
            newValue => Action.IsEnabled = newValue,
            affectsSummary: true);
    }

    public WaitMode BeforeWaitMode
    {
        get => Action.BeforeWait.Mode;
        set
        {
            if (Action.BeforeWait.Mode == value)
            {
                return;
            }

            SetActionValue(
                Action.BeforeWait.Mode,
                value,
                newValue => Action.BeforeWait.Mode = newValue);
            OnPropertyChanged(nameof(ShowsBeforeFixedWait));
            OnPropertyChanged(nameof(ShowsBeforeRandomWait));
        }
    }

    public int BeforeWaitDurationMs
    {
        get => Action.BeforeWait.DurationMs;
        set => SetActionValue(
            Action.BeforeWait.DurationMs,
            value,
            newValue => Action.BeforeWait.DurationMs = newValue);
    }

    public int BeforeWaitMinimumMs
    {
        get => Action.BeforeWait.MinimumMs;
        set => SetActionValue(
            Action.BeforeWait.MinimumMs,
            value,
            newValue => Action.BeforeWait.MinimumMs = newValue);
    }

    public int BeforeWaitMaximumMs
    {
        get => Action.BeforeWait.MaximumMs;
        set => SetActionValue(
            Action.BeforeWait.MaximumMs,
            value,
            newValue => Action.BeforeWait.MaximumMs = newValue);
    }

    public WaitMode AfterWaitMode
    {
        get => Action.AfterWait.Mode;
        set
        {
            if (Action.AfterWait.Mode == value)
            {
                return;
            }

            SetActionValue(
                Action.AfterWait.Mode,
                value,
                newValue => Action.AfterWait.Mode = newValue);
            OnPropertyChanged(nameof(ShowsAfterFixedWait));
            OnPropertyChanged(nameof(ShowsAfterRandomWait));
        }
    }

    public int AfterWaitDurationMs
    {
        get => Action.AfterWait.DurationMs;
        set => SetActionValue(
            Action.AfterWait.DurationMs,
            value,
            newValue => Action.AfterWait.DurationMs = newValue);
    }

    public int AfterWaitMinimumMs
    {
        get => Action.AfterWait.MinimumMs;
        set => SetActionValue(
            Action.AfterWait.MinimumMs,
            value,
            newValue => Action.AfterWait.MinimumMs = newValue);
    }

    public int AfterWaitMaximumMs
    {
        get => Action.AfterWait.MaximumMs;
        set => SetActionValue(
            Action.AfterWait.MaximumMs,
            value,
            newValue => Action.AfterWait.MaximumMs = newValue);
    }

    public FailureMode FailureMode
    {
        get => Action.FailurePolicy.Mode;
        set
        {
            if (Action.FailurePolicy.Mode == value)
            {
                return;
            }

            SetActionValue(
                Action.FailurePolicy.Mode,
                value,
                newValue => Action.FailurePolicy.Mode = newValue);
            OnPropertyChanged(nameof(ShowsRetrySettings));
        }
    }

    public int MaximumRetries
    {
        get => Action.FailurePolicy.MaximumRetries;
        set => SetActionValue(
            Action.FailurePolicy.MaximumRetries,
            value,
            newValue => Action.FailurePolicy.MaximumRetries = newValue);
    }

    public int RetryIntervalMs
    {
        get => Action.FailurePolicy.RetryIntervalMs;
        set => SetActionValue(
            Action.FailurePolicy.RetryIntervalMs,
            value,
            newValue => Action.FailurePolicy.RetryIntervalMs = newValue);
    }

    public RetryFailureBehavior AfterRetryFailure
    {
        get => Action.FailurePolicy.AfterRetryFailure;
        set => SetActionValue(
            Action.FailurePolicy.AfterRetryFailure,
            value,
            newValue => Action.FailurePolicy.AfterRetryFailure = newValue);
    }

    public abstract string TypeLabel { get; }

    public abstract string Summary { get; }

    public string DisplayName => string.IsNullOrWhiteSpace(Name) ? TypeLabel : Name;

    public bool ShowsBeforeFixedWait => BeforeWaitMode == WaitMode.Fixed;

    public bool ShowsBeforeRandomWait => BeforeWaitMode == WaitMode.Random;

    public bool ShowsAfterFixedWait => AfterWaitMode == WaitMode.Fixed;

    public bool ShowsAfterRandomWait => AfterWaitMode == WaitMode.Random;

    public bool ShowsRetrySettings => FailureMode == FailureMode.Retry;

    internal void SetSelectedFromOwner(bool value)
    {
        if (_isSelected == value)
        {
            return;
        }

        _isSelected = value;
        OnPropertyChanged(nameof(IsSelected));
    }

    internal void NotifyChildrenChanged()
    {
        OnPropertyChanged(nameof(Summary));
        NotifyModelChanged();
    }

    internal void SetPositionText(string value)
    {
        PositionText = value;
    }

    protected string GetString(string resourceKey)
    {
        return _localizationService.GetString(resourceKey);
    }

    protected void SetActionValue<T>(
        T currentValue,
        T value,
        Action<T> apply,
        bool affectsSummary = false,
        [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(currentValue, value))
        {
            return;
        }

        apply(value);
        OnPropertyChanged(propertyName);

        if (propertyName == nameof(Name))
        {
            OnPropertyChanged(nameof(DisplayName));
        }

        if (affectsSummary)
        {
            OnPropertyChanged(nameof(Summary));
        }

        NotifyModelChanged();
    }

    protected void NotifyModelChanged()
    {
        ModelChanged?.Invoke(this, EventArgs.Empty);
    }
}

public sealed class MouseActionEditorItemViewModel : ActionEditorItemViewModel
{
    private readonly ICoordinatePickerService? _coordinatePickerService;
    private readonly AutomationPreset? _preset;
    private readonly IActionCoordinateVisualizationService? _coordinateVisualizationService;
    private string _pickerStatus = string.Empty;
    private AutomationMouseAction MouseAction => (AutomationMouseAction)Action;

    public MouseActionEditorItemViewModel(
        AutomationMouseAction action,
        ILocalizationService localizationService,
        ICoordinatePickerService? coordinatePickerService = null,
        AutomationPreset? preset = null,
        IActionCoordinateVisualizationService? coordinateVisualizationService = null)
        : base(action, localizationService)
    {
        _coordinatePickerService = coordinatePickerService;
        _preset = preset;
        _coordinateVisualizationService = coordinateVisualizationService;
        PickTargetCommand = new AsyncRelayCommand(
            () => PickPositionAsync(isDragEnd: false),
            () => _coordinatePickerService is not null);
        PickDragEndCommand = new AsyncRelayCommand(
            () => PickPositionAsync(isDragEnd: true),
            () => _coordinatePickerService is not null);
        VisualizeCoordinatesCommand = new AsyncRelayCommand(
            VisualizeCoordinatesAsync,
            () => _coordinateVisualizationService is not null && _preset is not null);
        PickTargetButtonText = GetString("EditorPickTargetButton");
        PickDragEndButtonText = GetString("EditorPickDragEndButton");
        VisualizeCoordinatesButtonText = GetString("EditorVisualizeCoordinatesButton");
    }

    public ICommand PickTargetCommand { get; }

    public ICommand PickDragEndCommand { get; }

    public ICommand VisualizeCoordinatesCommand { get; }

    public string PickTargetButtonText { get; }

    public string PickDragEndButtonText { get; }

    public string VisualizeCoordinatesButtonText { get; }

    public bool CanPickCoordinates => _coordinatePickerService is not null;

    public string PickerStatus
    {
        get => _pickerStatus;
        private set => SetProperty(ref _pickerStatus, value);
    }

    public override string TypeLabel => GetString("EditorTypeMouse");

    public override string Summary
    {
        get
        {
            var operation = GetString($"EditorMouseOperation{Operation}");

            return Operation switch
            {
                MouseOperation.Move or MouseOperation.Click or MouseOperation.Drag =>
                    $"{operation} · ({TargetX}, {TargetY})",
                MouseOperation.Wheel => $"{operation} · {WheelDelta}",
                _ => $"{operation} · {GetString($"EditorMouseButton{Button}")}"
            };
        }
    }

    public MouseOperation Operation
    {
        get => MouseAction.Operation;
        set
        {
            if (MouseAction.Operation == value)
            {
                return;
            }

            MouseAction.Operation = value;

            if (value is MouseOperation.Move or MouseOperation.Click or MouseOperation.Drag)
            {
                MouseAction.Target ??= CreateDefaultTarget();
            }

            if (value == MouseOperation.Drag)
            {
                MouseAction.EndTarget ??= CreateDefaultTarget();
            }

            OnPropertyChanged();
            OnPropertyChanged(nameof(Summary));
            OnPropertyChanged(nameof(ShowsMouseButton));
            OnPropertyChanged(nameof(ShowsClickCount));
            OnPropertyChanged(nameof(ShowsWheelDelta));
            OnPropertyChanged(nameof(ShowsTarget));
            OnPropertyChanged(nameof(ShowsDragEnd));
            OnPropertyChanged(nameof(ShowsDragDuration));
            OnPropertyChanged(nameof(ShowsCoordinateVisualization));
            NotifyModelChanged();
        }
    }

    public bool ShowsMouseButton => Operation is
        MouseOperation.Click or
        MouseOperation.ButtonDown or
        MouseOperation.ButtonUp or
        MouseOperation.Drag;

    public bool ShowsClickCount => Operation == MouseOperation.Click;

    public bool ShowsWheelDelta => Operation == MouseOperation.Wheel;

    public bool ShowsTarget => Operation is
        MouseOperation.Move or
        MouseOperation.Click or
        MouseOperation.Drag;

    public bool ShowsDragEnd => Operation == MouseOperation.Drag;

    public bool ShowsDragDuration => Operation == MouseOperation.Drag;

    public bool ShowsCoordinateVisualization =>
        _coordinateVisualizationService is not null &&
        Operation is MouseOperation.Move or MouseOperation.Click or MouseOperation.Drag;

    public AutomationMouseButton Button
    {
        get => MouseAction.Button;
        set => SetActionValue(
            MouseAction.Button,
            value,
            newValue => MouseAction.Button = newValue,
            affectsSummary: true);
    }

    public int ClickCount
    {
        get => MouseAction.ClickCount;
        set => SetActionValue(
            MouseAction.ClickCount,
            value,
            newValue => MouseAction.ClickCount = newValue);
    }

    public int WheelDelta
    {
        get => MouseAction.WheelDelta;
        set => SetActionValue(
            MouseAction.WheelDelta,
            value,
            newValue => MouseAction.WheelDelta = newValue,
            affectsSummary: true);
    }

    public int DragDurationMs
    {
        get => MouseAction.DragDurationMs;
        set => SetActionValue(
            MouseAction.DragDurationMs,
            value,
            newValue => MouseAction.DragDurationMs = newValue);
    }

    public string TargetMonitor
    {
        get => MouseAction.Target?.MonitorDeviceName ?? string.Empty;
        set => SetTargetValue(
            TargetMonitor,
            value,
            (target, newValue) => target.MonitorDeviceName = newValue);
    }

    public int TargetX
    {
        get => MouseAction.Target?.X ?? 0;
        set => SetTargetValue(
            TargetX,
            value,
            (target, newValue) => target.X = newValue,
            affectsSummary: true);
    }

    public int TargetY
    {
        get => MouseAction.Target?.Y ?? 0;
        set => SetTargetValue(
            TargetY,
            value,
            (target, newValue) => target.Y = newValue,
            affectsSummary: true);
    }

    public int TargetRecordedWidth
    {
        get => MouseAction.Target?.RecordedWidth ?? 0;
        set => SetTargetValue(
            TargetRecordedWidth,
            value,
            (target, newValue) => target.RecordedWidth = newValue);
    }

    public int TargetRecordedHeight
    {
        get => MouseAction.Target?.RecordedHeight ?? 0;
        set => SetTargetValue(
            TargetRecordedHeight,
            value,
            (target, newValue) => target.RecordedHeight = newValue);
    }

    public uint TargetDpiX
    {
        get => MouseAction.Target?.DpiX ?? 0;
        set => SetTargetValue(
            TargetDpiX,
            value,
            (target, newValue) => target.DpiX = newValue);
    }

    public uint TargetDpiY
    {
        get => MouseAction.Target?.DpiY ?? 0;
        set => SetTargetValue(
            TargetDpiY,
            value,
            (target, newValue) => target.DpiY = newValue);
    }

    public int EndTargetX
    {
        get => MouseAction.EndTarget?.X ?? 0;
        set => SetEndTargetValue(
            EndTargetX,
            value,
            (target, newValue) => target.X = newValue);
    }

    public int EndTargetY
    {
        get => MouseAction.EndTarget?.Y ?? 0;
        set => SetEndTargetValue(
            EndTargetY,
            value,
            (target, newValue) => target.Y = newValue);
    }

    public void ApplyPickedPosition(TargetPosition position, bool isDragEnd)
    {
        ArgumentNullException.ThrowIfNull(position);
        var copy = new TargetPosition
        {
            CoordinateSpace = position.CoordinateSpace,
            MonitorDeviceName = position.MonitorDeviceName,
            X = position.X,
            Y = position.Y,
            RecordedWidth = position.RecordedWidth,
            RecordedHeight = position.RecordedHeight,
            DpiX = position.DpiX,
            DpiY = position.DpiY
        };

        if (isDragEnd)
        {
            MouseAction.EndTarget = copy;
            OnPropertyChanged(nameof(EndTargetX));
            OnPropertyChanged(nameof(EndTargetY));
        }
        else
        {
            MouseAction.Target = copy;
            OnPropertyChanged(nameof(TargetMonitor));
            OnPropertyChanged(nameof(TargetX));
            OnPropertyChanged(nameof(TargetY));
            OnPropertyChanged(nameof(TargetRecordedWidth));
            OnPropertyChanged(nameof(TargetRecordedHeight));
            OnPropertyChanged(nameof(TargetDpiX));
            OnPropertyChanged(nameof(TargetDpiY));
            OnPropertyChanged(nameof(Summary));
        }

        NotifyModelChanged();
    }

    private async Task PickPositionAsync(bool isDragEnd)
    {
        if (_coordinatePickerService is null)
        {
            return;
        }

        try
        {
            PickerStatus = string.Empty;
            var prompt = GetString(
                isDragEnd
                    ? "EditorCoordinatePickerDragEndPrompt"
                    : "EditorCoordinatePickerTargetPrompt");
            var position = await _coordinatePickerService.PickAsync(prompt);

            if (position is not null)
            {
                ApplyPickedPosition(position, isDragEnd);
            }
        }
        catch (Exception exception)
        {
            PickerStatus = string.Format(
                System.Globalization.CultureInfo.CurrentCulture,
                GetString("EditorCoordinatePickerFailedFormat"),
                exception.Message);
        }
    }

    private async Task VisualizeCoordinatesAsync()
    {
        if (_coordinateVisualizationService is null || _preset is null)
        {
            return;
        }

        try
        {
            PickerStatus = string.Empty;
            if (!await _coordinateVisualizationService.EditAsync(MouseAction, _preset))
            {
                return;
            }

            OnPropertyChanged(nameof(TargetMonitor));
            OnPropertyChanged(nameof(TargetX));
            OnPropertyChanged(nameof(TargetY));
            OnPropertyChanged(nameof(TargetRecordedWidth));
            OnPropertyChanged(nameof(TargetRecordedHeight));
            OnPropertyChanged(nameof(TargetDpiX));
            OnPropertyChanged(nameof(TargetDpiY));
            OnPropertyChanged(nameof(EndTargetX));
            OnPropertyChanged(nameof(EndTargetY));
            OnPropertyChanged(nameof(Summary));
            NotifyModelChanged();
        }
        catch (Exception exception)
        {
            PickerStatus = string.Format(
                System.Globalization.CultureInfo.CurrentCulture,
                GetString("CoordinateVisualizationFailedFormat"),
                exception.Message);
        }
    }

    private void SetTargetValue<T>(
        T currentValue,
        T value,
        Action<TargetPosition, T> apply,
        bool affectsSummary = false,
        [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(currentValue, value))
        {
            return;
        }

        MouseAction.Target ??= CreateDefaultTarget();
        apply(MouseAction.Target, value);
        OnPropertyChanged(propertyName);

        if (affectsSummary)
        {
            OnPropertyChanged(nameof(Summary));
        }

        NotifyModelChanged();
    }

    private void SetEndTargetValue<T>(
        T currentValue,
        T value,
        Action<TargetPosition, T> apply,
        [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(currentValue, value))
        {
            return;
        }

        MouseAction.EndTarget ??= CreateDefaultTarget();
        apply(MouseAction.EndTarget, value);
        OnPropertyChanged(propertyName);
        NotifyModelChanged();
    }

    internal static TargetPosition CreateDefaultTarget()
    {
        return new TargetPosition
        {
            MonitorDeviceName = "DISPLAY1",
            RecordedWidth = 1920,
            RecordedHeight = 1080,
            DpiX = 96,
            DpiY = 96
        };
    }
}

public sealed class KeyboardActionEditorItemViewModel : ActionEditorItemViewModel
{
    private KeyboardAction KeyboardAction => (KeyboardAction)Action;

    public KeyboardActionEditorItemViewModel(
        KeyboardAction action,
        ILocalizationService localizationService)
        : base(action, localizationService)
    {
    }

    public override string TypeLabel => GetString("EditorTypeKeyboard");

    public override string Summary =>
        $"{GetString($"EditorKeyboardOperation{Operation}")} · {Key}";

    public KeyboardOperation Operation
    {
        get => KeyboardAction.Operation;
        set => SetActionValue(
            KeyboardAction.Operation,
            value,
            newValue => KeyboardAction.Operation = newValue,
            affectsSummary: true);
    }

    public VirtualKey Key
    {
        get => KeyboardAction.Key;
        set => SetActionValue(
            KeyboardAction.Key,
            value,
            newValue => KeyboardAction.Key = newValue,
            affectsSummary: true);
    }
}

public sealed class TextInputActionEditorItemViewModel : ActionEditorItemViewModel
{
    private TextInputAction TextAction => (TextInputAction)Action;

    public TextInputActionEditorItemViewModel(
        TextInputAction action,
        ILocalizationService localizationService)
        : base(action, localizationService)
    {
    }

    public override string TypeLabel => GetString("EditorTypeTextInput");

    public override string Summary
    {
        get
        {
            var singleLine = Text.Replace("\r", string.Empty).Replace("\n", " ↵ ");
            return singleLine.Length <= 28 ? singleLine : $"{singleLine[..28]}…";
        }
    }

    public string Text
    {
        get => TextAction.Text;
        set => SetActionValue(
            TextAction.Text,
            value,
            newValue => TextAction.Text = newValue,
            affectsSummary: true);
    }
}

public sealed class DelayActionEditorItemViewModel : ActionEditorItemViewModel
{
    private DelayAction DelayAction => (DelayAction)Action;

    public DelayActionEditorItemViewModel(
        DelayAction action,
        ILocalizationService localizationService)
        : base(action, localizationService)
    {
    }

    public override string TypeLabel => GetString("EditorTypeDelay");

    public override string Summary => $"{DurationMs} ms";

    public int DurationMs
    {
        get => DelayAction.DurationMs;
        set => SetActionValue(
            DelayAction.DurationMs,
            value,
            newValue => DelayAction.DurationMs = newValue,
            affectsSummary: true);
    }
}

public sealed class ActionGroupEditorItemViewModel : ActionEditorItemViewModel
{
    private ActionGroup Group => (ActionGroup)Action;

    public ActionGroupEditorItemViewModel(
        ActionGroup action,
        ILocalizationService localizationService)
        : base(action, localizationService)
    {
    }

    public override string TypeLabel => GetString("EditorTypeGroup");

    public override string Summary =>
        $"{Children.Count} {GetString("EditorActionCountUnit")} · {GetString($"EditorLoopMode{LoopMode}")}";

    public LoopMode LoopMode
    {
        get => Group.Loop.Mode;
        set
        {
            if (Group.Loop.Mode == value)
            {
                return;
            }

            SetActionValue(
                Group.Loop.Mode,
                value,
                newValue => Group.Loop.Mode = newValue,
                affectsSummary: true);
            OnPropertyChanged(nameof(ShowsLoopCount));
            OnPropertyChanged(nameof(ShowsLoopDuration));
        }
    }

    public int LoopCount
    {
        get => Group.Loop.Count;
        set => SetActionValue(
            Group.Loop.Count,
            value,
            newValue => Group.Loop.Count = newValue);
    }

    public int LoopDurationMs
    {
        get => Group.Loop.DurationMs;
        set => SetActionValue(
            Group.Loop.DurationMs,
            value,
            newValue => Group.Loop.DurationMs = newValue);
    }

    public bool ShowsLoopCount => LoopMode == LoopMode.FixedCount;

    public bool ShowsLoopDuration => LoopMode == LoopMode.Duration;
}
