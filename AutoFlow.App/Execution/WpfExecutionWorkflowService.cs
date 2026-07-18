using System.Windows;
using System.Windows.Threading;
using AutoFlow.Core.Automation.Models;
using AutoFlow.Core.Displays;
using AutoFlow.Core.Execution;
using AutoFlow.Core.Input;
using AutoFlow.Core.Logging;
using AutoFlow.Core.Localization;
using AutoFlow.Core.Windows;
using AutoFlow.Windows.Displays;
using AutoFlow.Windows.Execution;
using AutoFlow.Windows.Input;
using AutoFlow.Windows.Windows;

namespace AutoFlow.App.Execution;

public sealed class WpfExecutionWorkflowService : IExecutionWorkflowService, IExecutionActionLifecycle
{
    private readonly Window _owner;
    private readonly IDisplayMonitorService _displayMonitorService;
    private readonly IWindowCatalogService _windowCatalogService;
    private readonly IAutoFlowLogger _logger;
    private readonly Dispatcher _dispatcher;
    private readonly DispatcherTimer _timer;
    private readonly ILocalizationService _localizationService;
    private readonly NativeWindowBoundsService _windowBoundsService = new();
    private readonly NativeNoActivateWindowService _noActivateWindowService = new();
    private AutomationExecutionEngine? _engine;
    private ExecutionStatusWindow? _statusWindow;
    private ITargetPositionResolver? _activeResolver;
    private IReadOnlyList<DisplayMonitorSnapshot> _activeMonitors = [];
    private bool _statusHiddenForAction;
    private bool _ownerIsClosing;
    private string? _executionNotice;

    public WpfExecutionWorkflowService(
        Window owner,
        IDisplayMonitorService displayMonitorService,
        IWindowCatalogService windowCatalogService,
        IAutoFlowLogger logger,
        ILocalizationService localizationService,
        Dispatcher dispatcher)
    {
        _owner = owner ?? throw new ArgumentNullException(nameof(owner));
        _displayMonitorService = displayMonitorService
            ?? throw new ArgumentNullException(nameof(displayMonitorService));
        _windowCatalogService = windowCatalogService
            ?? throw new ArgumentNullException(nameof(windowCatalogService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _localizationService = localizationService
            ?? throw new ArgumentNullException(nameof(localizationService));
        _dispatcher = dispatcher ?? throw new ArgumentNullException(nameof(dispatcher));
        _timer = new DispatcherTimer(
            TimeSpan.FromMilliseconds(250),
            DispatcherPriority.Background,
            (_, _) => PublishSnapshot(),
            dispatcher);
        _owner.Closing += (_, _) => _ownerIsClosing = true;
    }

    public event EventHandler<ExecutionSnapshot>? SnapshotChanged;

    public ExecutionSnapshot Snapshot => _engine?.Snapshot ?? new ExecutionSnapshot(
        null,
        ExecutionState.Idle,
        0,
        0,
        0,
        null,
        TimeSpan.Zero);

    public bool IsActive => Snapshot.State is
        ExecutionState.Starting or
        ExecutionState.Running or
        ExecutionState.Paused or
        ExecutionState.WaitingForTarget or
        ExecutionState.Stopping;

    public async Task<ExecutionResult> StartAsync(
        AutomationPreset preset,
        bool confirmInfiniteGroupRisk,
        bool isUnsavedVersion = false,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(preset);
        if (IsActive)
        {
            throw new InvalidOperationException("已有自动化任务正在运行。");
        }

        try
        {
            _activeMonitors = _displayMonitorService.GetMonitors();
            _executionNotice = isUnsavedVersion
                ? _localizationService.GetString("ExecutionUnsavedVersionNotice")
                : null;
            _owner.Hide();
            _statusWindow = CreateStatusWindow();
            _statusWindow.Show();
            _engine = CreateEngine(preset);
            _engine.SnapshotChanged += OnEngineSnapshotChanged;
            _timer.Start();
            return await _engine.StartAsync(
                preset,
                new ExecutionRunOptions
                {
                    ConfirmInfiniteGroupWithFollowingActions = confirmInfiniteGroupRisk
                },
                cancellationToken);
        }
        finally
        {
            _timer.Stop();
            PublishSnapshot();
            if (_engine is not null)
            {
                _engine.SnapshotChanged -= OnEngineSnapshotChanged;
            }

            if (_statusWindow is not null)
            {
                _statusWindow.Close();
                _statusWindow = null;
            }

            _activeResolver = null;
            _activeMonitors = [];
            _statusHiddenForAction = false;
            RestoreOwner();
        }
    }

    public void Pause() => RequireEngine().Pause();

    public void Resume() => RequireEngine().Resume();

    public void Step() => RequireEngine().Step();

    public Task StopAsync() => _engine?.StopAsync() ?? Task.CompletedTask;

    public async Task BeforeActionAsync(
        AutomationAction action,
        AutomationExecutionContext context,
        CancellationToken cancellationToken)
    {
        if (_statusWindow is null || _activeResolver is null)
        {
            return;
        }

        IReadOnlyList<ScreenPoint> path;
        try
        {
            path = ResolveActionPath(action, _activeResolver);
        }
        catch (ExecutionTargetUnavailableException)
        {
            path = [];
        }
        await _dispatcher.InvokeAsync(() =>
        {
            if (_statusWindow is null)
            {
                return;
            }

            _statusWindow.RestoreAfterAction();
            _statusHiddenForAction = false;
            if (path.Count == 0)
            {
                return;
            }

            var current = _statusWindow.ScreenBounds;
            var placement = ExecutionOverlayPlacementPlanner.Choose(
                current,
                current.Width,
                current.Height,
                _activeMonitors,
                path);
            if (placement is { } safePlacement)
            {
                _statusWindow.MoveTo(safePlacement);
            }
            else
            {
                _statusWindow.HideForAction();
                _statusHiddenForAction = true;
            }
        }, DispatcherPriority.Send, cancellationToken);
    }

    public async Task AfterActionAsync(
        AutomationAction action,
        AutomationExecutionContext context)
    {
        if (!_statusHiddenForAction)
        {
            return;
        }

        await _dispatcher.InvokeAsync(() =>
        {
            _statusWindow?.RestoreAfterAction();
            _statusHiddenForAction = false;
        }, DispatcherPriority.Send);
    }

    private AutomationExecutionEngine CreateEngine(AutomationPreset preset)
    {
        ITargetPositionResolver resolver = preset.TargetMode == TargetMode.WindowBound
            ? new WindowTargetPositionResolver(
                _windowCatalogService,
                preset.WindowTarget ?? throw new InvalidOperationException("预设缺少目标窗口。"),
                DisplayCoordinateAdaptation.OriginalPixels)
            : new MonitorTargetPositionResolver(
                _displayMonitorService,
                DisplayCoordinateAdaptation.OriginalPixels);
        _activeResolver = resolver;
        var registry = new ActionExecutorRegistry(
        [
            new MouseActionExecutor(new MouseInputService(), resolver),
            new KeyboardActionExecutor(new KeyboardInputService()),
            new TextInputActionExecutor(new TextInputService()),
            new DelayActionExecutor()
        ]);
        return new AutomationExecutionEngine(
            registry,
            logger: _logger,
            targetAvailabilityService: new WindowExecutionTargetAvailabilityService(
                _windowCatalogService,
                resolver),
            actionLifecycle: this);
    }

    private AutomationExecutionEngine RequireEngine() =>
        _engine ?? throw new InvalidOperationException("当前没有自动化任务。");

    private void OnEngineSnapshotChanged(object? sender, ExecutionSnapshot snapshot)
    {
        if (_dispatcher.CheckAccess())
        {
            _statusWindow?.UpdateSnapshot(snapshot, _executionNotice);
            SnapshotChanged?.Invoke(this, snapshot);
        }
        else
        {
            _ = _dispatcher.BeginInvoke(
                () =>
                {
                    _statusWindow?.UpdateSnapshot(snapshot, _executionNotice);
                    SnapshotChanged?.Invoke(this, snapshot);
                },
                DispatcherPriority.Background);
        }
    }

    private void PublishSnapshot()
    {
        var snapshot = Snapshot;
        _statusWindow?.UpdateSnapshot(snapshot, _executionNotice);
        SnapshotChanged?.Invoke(this, snapshot);
    }

    private ExecutionStatusWindow CreateStatusWindow()
    {
        var window = new ExecutionStatusWindow(
            _localizationService,
            _windowBoundsService,
            _noActivateWindowService,
            _activeMonitors);
        window.PauseRequested += (_, _) => TryControl(Pause);
        window.ResumeRequested += (_, _) => TryControl(Resume);
        window.StepRequested += (_, _) => TryControl(Step);
        window.StopRequested += (_, _) => _ = StopAsync();
        return window;
    }

    private static IReadOnlyList<ScreenPoint> ResolveActionPath(
        AutomationAction action,
        ITargetPositionResolver resolver)
    {
        if (action is not MouseAction mouse || mouse.Operation == MouseOperation.Wheel)
        {
            return [];
        }

        var points = new List<ScreenPoint>(2);
        if (mouse.Target is not null)
        {
            points.Add(resolver.Resolve(mouse.Target));
        }

        if (mouse.Operation == MouseOperation.Drag && mouse.EndTarget is not null)
        {
            points.Add(resolver.Resolve(mouse.EndTarget));
        }

        return points;
    }

    private static void TryControl(Action action)
    {
        try
        {
            action();
        }
        catch (InvalidOperationException)
        {
            // A snapshot can change between button rendering and the click.
        }
    }

    private void RestoreOwner()
    {
        if (_ownerIsClosing || !_owner.IsLoaded)
        {
            return;
        }

        _owner.Show();
        _owner.Activate();
    }
}
