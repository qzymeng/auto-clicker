using System.Windows;
using System.Windows.Threading;
using AutoFlow.Core.Automation.Models;
using AutoFlow.Core.Configuration;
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
using AutoFlow.Storage.Logging;

namespace AutoFlow.App.Execution;

public sealed class WpfExecutionWorkflowService :
    IExecutionWorkflowService,
    IExecutionActionLifecycle,
    IExecutionFailureArtifactService
{
    private readonly Window _owner;
    private readonly IDisplayMonitorService _displayMonitorService;
    private readonly IWindowCatalogService _windowCatalogService;
    private readonly IAutoFlowLogger _logger;
    private readonly Dispatcher _dispatcher;
    private readonly DispatcherTimer _timer;
    private readonly ILocalizationService _localizationService;
    private readonly LogConfiguration _logConfiguration;
    private readonly IVirtualDesktopCaptureService _desktopCaptureService;
    private readonly string _executionsRoot;
    private readonly NativeWindowBoundsService _windowBoundsService = new();
    private readonly NativeNoActivateWindowService _noActivateWindowService = new();
    private AutomationExecutionEngine? _engine;
    private ExecutionStatusWindow? _statusWindow;
    private ITargetPositionResolver? _activeResolver;
    private IReadOnlyList<DisplayMonitorSnapshot> _activeMonitors = [];
    private bool _statusHiddenForAction;
    private bool _ownerIsClosing;
    private bool _ownerWasVisibleBeforeExecution;
    private string? _executionNotice;
    private LocalExecutionLogSession? _executionLogSession;

    public WpfExecutionWorkflowService(
        Window owner,
        IDisplayMonitorService displayMonitorService,
        IWindowCatalogService windowCatalogService,
        IAutoFlowLogger logger,
        ILocalizationService localizationService,
        Dispatcher dispatcher,
        LogConfiguration logConfiguration,
        IVirtualDesktopCaptureService? desktopCaptureService = null,
        string? executionsRoot = null)
    {
        _owner = owner ?? throw new ArgumentNullException(nameof(owner));
        _displayMonitorService = displayMonitorService
            ?? throw new ArgumentNullException(nameof(displayMonitorService));
        _windowCatalogService = windowCatalogService
            ?? throw new ArgumentNullException(nameof(windowCatalogService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _localizationService = localizationService
            ?? throw new ArgumentNullException(nameof(localizationService));
        _logConfiguration = logConfiguration
            ?? throw new ArgumentNullException(nameof(logConfiguration));
        _desktopCaptureService = desktopCaptureService
            ?? new GdiVirtualDesktopCaptureService();
        _executionsRoot = executionsRoot
            ?? LocalExecutionLogSession.GetDefaultExecutionsRoot();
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

    public IReadOnlyList<DisplayMonitorSnapshot> GetAvailableMonitors() =>
        _displayMonitorService.GetMonitors();

    public async Task<ExecutionResult> StartAsync(
        AutomationPreset preset,
        bool confirmInfiniteGroupRisk,
        bool isUnsavedVersion = false,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(preset);
        if (!_dispatcher.CheckAccess())
        {
            var dispatchedTask = await _dispatcher.InvokeAsync(
                () => StartAsync(
                    preset,
                    confirmInfiniteGroupRisk,
                    isUnsavedVersion,
                    cancellationToken),
                DispatcherPriority.Send,
                cancellationToken);
            return await dispatchedTask.ConfigureAwait(false);
        }

        if (IsActive)
        {
            throw new InvalidOperationException("已有自动化任务正在运行。");
        }

        try
        {
            var executionId = Guid.NewGuid();
            PrepareExecutionLogging(preset, executionId);
            _activeMonitors = _displayMonitorService.GetMonitors();
            _executionNotice = isUnsavedVersion
                ? _localizationService.GetString("ExecutionUnsavedVersionNotice")
                : null;
            _ownerWasVisibleBeforeExecution = _owner.IsVisible;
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
                    ExecutionId = executionId,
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
            if (_executionLogSession is not null)
            {
                try
                {
                    await _executionLogSession.DisposeAsync();
                }
                catch (Exception exception)
                {
                    _logger.Log(
                        LogLevel.Warning,
                        "execution.log-session-close-failed",
                        exception.Message,
                        exception);
                }

                _executionLogSession = null;
            }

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
        catch (Exception)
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

    public async ValueTask CaptureAsync(
        ExecutionFailureContext context,
        CancellationToken cancellationToken = default)
    {
        var session = _executionLogSession;
        if (session is null)
        {
            _logger.Log(
                LogLevel.Warning,
                "execution.failure-screenshot-skipped-no-session",
                "跳过失败截图：执行日志会话未创建。");
            return;
        }

        _logger.Log(
            LogLevel.Information,
            "execution.failure-screenshot-starting",
            $"开始截取失败截图，动作序号：{context.ActionIndex}。");

        var restoreWindow = false;
        try
        {
            await _dispatcher.InvokeAsync(() =>
            {
                restoreWindow = _statusWindow?.IsVisible == true;
                if (restoreWindow)
                {
                    _statusWindow?.HideForAction();
                }
            }, DispatcherPriority.Send);

            await Task.Delay(60, cancellationToken).ConfigureAwait(false);
            var image = _desktopCaptureService.Capture();
            _logger.Log(
                LogLevel.Information,
                "execution.failure-screenshot-captured",
                $"虚拟桌面捕获完成，尺寸：{image.Width}x{image.Height}。");
            var path = session.CreateFailureScreenshotPath(context.ActionIndex);
            WpfPngScreenshotWriter.Save(image, path);
            _logger.Log(
                LogLevel.Information,
                "execution.failure-screenshot-created",
                $"动作失败截图已保存：{path}");
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger.Log(
                LogLevel.Error,
                "execution.failure-screenshot-failed",
                $"失败截图保存异常：{exception.GetType().Name}: {exception.Message}",
                exception);
        }
        finally
        {
            if (restoreWindow)
            {
                try
                {
                    await _dispatcher.InvokeAsync(
                        () => _statusWindow?.RestoreAfterAction(),
                        DispatcherPriority.Send);
                }
                catch (Exception restoreException)
                {
                    _logger.Log(
                        LogLevel.Warning,
                        "execution.status-window-restore-failed",
                        $"恢复执行浮窗失败：{restoreException.Message}",
                        restoreException);
                }
            }
        }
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
            actionLifecycle: this,
            observer: _executionLogSession,
            failureArtifactService: this);
    }

    private void PrepareExecutionLogging(AutomationPreset preset, Guid executionId)
    {
        try
        {
            var cleanup = new ExecutionLogCleanupService().Clean(
                _executionsRoot,
                _logConfiguration,
                DateTimeOffset.UtcNow);
            if (cleanup.DeletedExecutionDirectories > 0 || cleanup.DeletedScreenshots > 0)
            {
                _logger.Log(
                    LogLevel.Information,
                    "execution.logs-cleaned",
                    $"已清理 {cleanup.DeletedExecutionDirectories} 个过期执行目录和 {cleanup.DeletedScreenshots} 张超量截图。");
            }

            _executionLogSession = new LocalExecutionLogSession(
                _executionsRoot,
                preset,
                executionId);
            _logger.Log(
                LogLevel.Information,
                "execution.log-session-created",
                $"执行日志目录：{_executionLogSession.DirectoryPath}");
        }
        catch (Exception exception)
        {
            _executionLogSession = null;
            _logger.Log(
                LogLevel.Warning,
                "execution.log-session-create-failed",
                exception.Message,
                exception);
        }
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

        if (_ownerWasVisibleBeforeExecution)
        {
            _owner.Show();
            _owner.Activate();
        }
    }
}
