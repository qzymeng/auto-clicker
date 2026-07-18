using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using System.Collections.Concurrent;
using AutoFlow.App.Editor;
using AutoFlow.App.Security;
using AutoFlow.Core.Configuration;
using AutoFlow.Core.Localization;
using AutoFlow.Core.Recording;
using AutoFlow.Core.Automation.Models;
using AutoFlow.Core.Displays;
using AutoFlow.Core.Windows;
using AutoFlow.Core.Input;
using AutoFlow.Windows.Displays;
using AutoFlow.Windows.Recording;
using AutoFlow.Windows.Security;
using AutoFlow.Windows.Windows;

namespace AutoFlow.App.Recording;

internal sealed class WpfRecordingWorkflowService : IRecordingWorkflowService
{
    private readonly RecordingConfiguration _configuration;
    private readonly RecordingConverter _converter = new();
    private readonly IDisplayMonitorService _displayMonitorService;
    private readonly IWindowCatalogService _windowCatalogService;
    private readonly ProcessIntegrityService _integrityService = new();
    private readonly ILocalizationService _localizationService;
    private readonly Window _owner;
    private readonly DispatcherTimer _integrityTimer;
    private readonly DispatcherTimer _statusTimer;
    private GlobalHotKeyRegistration? _stopHotKey;
    private GlobalInputRecorder? _recorder;
    private RecordingStatusWindow? _statusWindow;
    private RecordingActionCounter? _actionCounter;
    private HwndSource? _windowSource;
    private TaskCompletionSource? _stopSignal;
    private ProcessIntegritySnapshot? _blockedProcess;
    private long _startedTimestamp;
    private bool _isRunning;
    private AutomationPreset? _recordingPreset;
    private WindowSnapshot? _recordingTargetWindow;
    private bool _pointerOutsideTarget;
    private readonly ConcurrentDictionary<RawInputEvent, byte> _ignoredWindowClickEvents =
        new(ReferenceEqualityComparer.Instance);
    private readonly object _windowPointerFilterSync = new();
    private readonly Dictionary<AutomationMouseButton, RawInputEvent> _acceptedMouseDownEvents = [];

    public WpfRecordingWorkflowService(
        Window owner,
        ILocalizationService localizationService,
        RecordingConfiguration configuration,
        IDisplayMonitorService displayMonitorService,
        IWindowCatalogService windowCatalogService)
    {
        _owner = owner ?? throw new ArgumentNullException(nameof(owner));
        _localizationService = localizationService
            ?? throw new ArgumentNullException(nameof(localizationService));
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        _displayMonitorService = displayMonitorService
            ?? throw new ArgumentNullException(nameof(displayMonitorService));
        _windowCatalogService = windowCatalogService
            ?? throw new ArgumentNullException(nameof(windowCatalogService));
        _statusTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
        _statusTimer.Tick += OnStatusTimerTick;
        _integrityTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
        _integrityTimer.Tick += OnIntegrityTimerTick;
    }

    public async Task RecordAsync(
        ActionEditorViewModel editor,
        Func<Task<bool>> saveBeforeElevationAsync)
    {
        ArgumentNullException.ThrowIfNull(editor);
        ArgumentNullException.ThrowIfNull(saveBeforeElevationAsync);

        if (_isRunning)
        {
            return;
        }

        var optionsWindow = new RecordingOptionsWindow(
            _owner,
            _localizationService,
            _configuration,
            editor.TargetMode == TargetMode.WindowBound
                ? Get("RecordingWindowBoundWarning")
                : null);
        if (optionsWindow.ShowDialog() != true)
        {
            return;
        }

        _isRunning = true;
        _recordingPreset = editor.Preset;
        _pointerOutsideTarget = false;
        _ignoredWindowClickEvents.Clear();
        lock (_windowPointerFilterSync)
        {
            _acceptedMouseDownEvents.Clear();
        }
        _owner.Hide();

        if (_configuration.CountdownSeconds > 0)
        {
            try
            {
                var countdownViewModel = new RecordingCountdownViewModel(
                    _configuration.CountdownSeconds,
                    Get("RecordingCountdownHeading"),
                    Get("RecordingCountdownDescription"),
                    Get("PresetCancelButton"));
                var countdownWindow = new RecordingCountdownWindow(owner: null, countdownViewModel);
                if (countdownWindow.ShowDialog() != true)
                {
                    RestoreOwner();
                    _isRunning = false;
                    return;
                }
            }
            catch (Exception exception)
            {
                RestoreOwner();
                _isRunning = false;
                ShowMessage(
                    string.Format(CultureInfo.CurrentCulture, Get("RecordingFailedFormat"), exception.Message),
                    MessageBoxImage.Error);
                return;
            }
        }

        RecordingCaptureResult? capture = null;
        Exception? failure = null;

        try
        {
            StartCapture(optionsWindow.SelectedOptions);
            await _stopSignal!.Task;

            _statusTimer.Stop();
            _integrityTimer.Stop();
            capture = await _recorder!.StopAsync();
            if (_blockedProcess is null &&
                _integrityService.TryGetHigherIntegrityForegroundProcess(out var blocked))
            {
                _blockedProcess = blocked;
            }
        }
        catch (Exception exception)
        {
            failure = exception;
        }
        finally
        {
            await CleanupCaptureAsync();
            RestoreOwner();
            _isRunning = false;
        }

        if (failure is not null)
        {
            ShowMessage(
                string.Format(CultureInfo.CurrentCulture, Get("RecordingFailedFormat"), failure.Message),
                MessageBoxImage.Error);
            return;
        }

        if (_blockedProcess is not null)
        {
            var process = _blockedProcess;
            _blockedProcess = null;
            if (ShowPermissionBoundaryPrompt(process.ProcessName) == MessageBoxResult.Yes &&
                await saveBeforeElevationAsync() &&
                ElevationService.RestartCurrentProcessElevated())
            {
                Application.Current.Shutdown();
            }

            return;
        }

        int appendedCount;
        try
        {
            IReadOnlyList<RawInputEvent> events = capture!.Events
                .Where(input => !_ignoredWindowClickEvents.ContainsKey(input))
                .ToArray();
            WindowSnapshot? targetWindow = null;
            if (editor.TargetMode == TargetMode.WindowBound &&
                editor.Preset.WindowTarget is not null)
            {
                var match = WindowTargetMatcher.Match(
                    editor.Preset.WindowTarget,
                    _windowCatalogService.GetVisibleWindows());
                targetWindow = match.Status == WindowTargetMatchStatus.Matched
                    ? match.Window
                    : null;
            }

            var actions = _converter.Convert(
                events,
                optionsWindow.SelectedOptions,
                _displayMonitorService.GetMonitors());
            if (targetWindow is not null)
            {
                RecordingTargetCoordinateTransformer.ConvertToWindowClient(
                    actions,
                    targetWindow.ClientBounds,
                    _displayMonitorService.GetMonitors());
                actions = RecordingTargetCoordinateTransformer.RemoveUnconvertibleWindowActions(
                    actions);
            }

            appendedCount = editor.AppendRecordedActions(actions);
        }
        catch (Exception exception)
        {
            ShowMessage(
                string.Format(CultureInfo.CurrentCulture, Get("RecordingFailedFormat"), exception.Message),
                MessageBoxImage.Error);
            return;
        }

        if (capture.DroppedEventCount > 0)
        {
            ShowMessage(
                string.Format(
                    CultureInfo.CurrentCulture,
                    Get("RecordingDroppedWarningFormat"),
                    capture.DroppedEventCount,
                    appendedCount),
                MessageBoxImage.Warning);
        }
        else if (appendedCount == 0)
        {
            ShowMessage(Get("RecordingEmptyMessage"), MessageBoxImage.Information);
        }
    }

    private void StartCapture(RecordingOptions options)
    {
        _stopSignal = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _blockedProcess = null;
        _stopHotKey = new GlobalHotKeyRegistration();
        _recorder = new GlobalInputRecorder();
        _actionCounter = new RecordingActionCounter(options, ShouldIgnoreForActionCount);
        _statusWindow = new RecordingStatusWindow(_localizationService);
        _statusWindow.StopRequested += OnStopRequested;
        var statusHandle = new WindowInteropHelper(_statusWindow).EnsureHandle();
        _recorder.IgnoredWindowHandle = statusHandle;
        _recorder.StopShortcutPressed += OnStopShortcutPressed;
        _recorder.InputCaptured += OnInputCaptured;

        var ownerHandle = new WindowInteropHelper(_owner).Handle;
        _windowSource = HwndSource.FromHwnd(ownerHandle);
        _windowSource?.AddHook(OnWindowMessage);
        _stopHotKey.Register(ownerHandle);
        _recorder.Start();

        _statusWindow.Show();
        RefreshRecordingTarget();
        _startedTimestamp = Stopwatch.GetTimestamp();
        _statusTimer.Start();
        _integrityTimer.Start();
    }

    private async Task CleanupCaptureAsync()
    {
        _statusTimer.Stop();
        _integrityTimer.Stop();
        _windowSource?.RemoveHook(OnWindowMessage);
        _windowSource = null;
        _stopHotKey?.Dispose();
        _stopHotKey = null;

        if (_statusWindow is not null)
        {
            _statusWindow.StopRequested -= OnStopRequested;
            _statusWindow.Close();
            _statusWindow = null;
        }

        if (_recorder is not null)
        {
            _recorder.StopShortcutPressed -= OnStopShortcutPressed;
            _recorder.InputCaptured -= OnInputCaptured;
            await _recorder.DisposeAsync();
            _recorder = null;
        }

        _actionCounter = null;
        _recordingPreset = null;
        _recordingTargetWindow = null;
        _pointerOutsideTarget = false;
        _stopSignal = null;
    }

    private void RestoreOwner()
    {
        if (!_owner.IsVisible)
        {
            _owner.Show();
        }

        if (_owner.WindowState == WindowState.Minimized)
        {
            _owner.WindowState = WindowState.Normal;
        }

        var wasTopmost = _owner.Topmost;
        _owner.Topmost = true;
        _owner.Activate();
        _owner.Focus();
        _owner.Topmost = wasTopmost;
    }

    private IntPtr OnWindowMessage(
        IntPtr windowHandle,
        int message,
        IntPtr parameter,
        IntPtr data,
        ref bool handled)
    {
        if (_stopHotKey?.IsStopMessage(message, parameter) == true)
        {
            handled = true;
            RequestStop();
        }

        return IntPtr.Zero;
    }

    private void OnStopShortcutPressed(object? sender, EventArgs e) =>
        _ = _owner.Dispatcher.InvokeAsync(RequestStop);

    private void OnStopRequested(object? sender, EventArgs e) => RequestStop();

    private void OnInputCaptured(object? sender, RawInputEvent input)
    {
        _actionCounter?.Add(input);
        if (_recordingPreset?.TargetMode == TargetMode.WindowBound &&
            input.Kind is RawInputEventKind.MouseMove or
                RawInputEventKind.MouseButtonDown or
                RawInputEventKind.MouseButtonUp or
                RawInputEventKind.MouseWheel)
        {
            _pointerOutsideTarget = _recordingTargetWindow is null ||
                !Contains(_recordingTargetWindow.ClientBounds, input.ScreenX, input.ScreenY);
        }
    }

    private void RequestStop() => _stopSignal?.TrySetResult();

    private void OnStatusTimerTick(object? sender, EventArgs e)
    {
        if (_actionCounter is null || _statusWindow is null)
        {
            return;
        }

        _statusWindow.Update(
            Stopwatch.GetElapsedTime(_startedTimestamp),
            _actionCounter.Count);
        RefreshRecordingTarget();
        if (_recordingPreset?.TargetMode == TargetMode.WindowBound)
        {
            var hasError = _recordingTargetWindow is null || _pointerOutsideTarget;
            _statusWindow.UpdateCompatibility(
                _recordingTargetWindow is null
                    ? Get("RecordingWindowTargetUnavailable")
                    : _pointerOutsideTarget
                        ? Get("RecordingPointerOutsideTarget")
                        : string.Format(
                            CultureInfo.CurrentCulture,
                            Get("RecordingPointerInsideTargetFormat"),
                            _recordingTargetWindow.Title),
                hasError);
        }
    }

    private void RefreshRecordingTarget()
    {
        if (_recordingPreset?.TargetMode != TargetMode.WindowBound ||
            _recordingPreset.WindowTarget is null)
        {
            _recordingTargetWindow = null;
            return;
        }

        var match = WindowTargetMatcher.Match(
            _recordingPreset.WindowTarget,
            _windowCatalogService.GetVisibleWindows());
        _recordingTargetWindow = match.Status == WindowTargetMatchStatus.Matched
            ? match.Window
            : null;
    }

    private bool ShouldIgnoreForActionCount(RawInputEvent input)
    {
        if (_recordingPreset?.TargetMode != TargetMode.WindowBound ||
            _recordingTargetWindow is null)
        {
            return false;
        }

        if (input.Kind == RawInputEventKind.MouseMove)
        {
            var shouldIgnoreMove = !Contains(
                _recordingTargetWindow.ClientBounds,
                input.ScreenX,
                input.ScreenY);
            if (shouldIgnoreMove)
            {
                _ignoredWindowClickEvents.TryAdd(input, 0);
            }

            return shouldIgnoreMove;
        }

        if (input.Kind is not (RawInputEventKind.MouseButtonDown or
                RawInputEventKind.MouseButtonUp) ||
            input.MouseButton is not (AutomationMouseButton.Left or AutomationMouseButton.Right))
        {
            return false;
        }

        try
        {
            var windowAtPoint = _windowCatalogService.GetWindowAtScreenPoint(
                input.ScreenX,
                input.ScreenY);
            var isInsideTarget = windowAtPoint?.Handle == _recordingTargetWindow.Handle;
            lock (_windowPointerFilterSync)
            {
                var button = input.MouseButton.Value;
                if (input.Kind == RawInputEventKind.MouseButtonDown)
                {
                    if (isInsideTarget)
                    {
                        _acceptedMouseDownEvents[button] = input;
                        return false;
                    }

                    _ignoredWindowClickEvents.TryAdd(input, 0);
                    _acceptedMouseDownEvents.Remove(button);
                    return true;
                }

                var hasAcceptedDown = _acceptedMouseDownEvents.Remove(button, out var downEvent);
                if (isInsideTarget && hasAcceptedDown)
                {
                    return false;
                }

                _ignoredWindowClickEvents.TryAdd(input, 0);
                if (downEvent is not null)
                {
                    _ignoredWindowClickEvents.TryAdd(downEvent, 0);
                }

                return true;
            }
        }
        catch
        {
            return false;
        }
    }

    private static bool Contains(WindowClientBounds bounds, int screenX, int screenY) =>
        screenX >= bounds.Left && screenX < bounds.Left + bounds.Width &&
        screenY >= bounds.Top && screenY < bounds.Top + bounds.Height;

    private void OnIntegrityTimerTick(object? sender, EventArgs e)
    {
        if (_blockedProcess is not null ||
            !_integrityService.TryGetHigherIntegrityForegroundProcess(out var process) ||
            process is null)
        {
            return;
        }

        _blockedProcess = process;
        RequestStop();
    }

    private MessageBoxResult ShowPermissionBoundaryPrompt(string processName)
    {
        var wasTopmost = _owner.Topmost;
        try
        {
            _owner.Topmost = true;
            _owner.Activate();
            return MessageBox.Show(
                _owner,
                string.Format(
                    CultureInfo.CurrentCulture,
                    Get("RecordingPermissionBoundaryMessageFormat"),
                    processName),
                Get("RecordingPermissionBoundaryTitle"),
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);
        }
        finally
        {
            _owner.Topmost = wasTopmost;
        }
    }

    private void ShowMessage(string message, MessageBoxImage image) =>
        MessageBox.Show(
            _owner,
            message,
            Get("RecordingMessageTitle"),
            MessageBoxButton.OK,
            image);

    private string Get(string resourceKey) => _localizationService.GetString(resourceKey);
}
