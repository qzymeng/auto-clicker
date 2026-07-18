using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using AutoFlow.App.Security;
using AutoFlow.Core.Recording;
using AutoFlow.Windows.Displays;
using AutoFlow.Windows.Recording;
using AutoFlow.Windows.Security;

namespace AutoFlow.App.Diagnostics;

public partial class RecordingTestWindow : Window
{
    private readonly RecordingConverter _converter = new();
    private readonly DisplayMonitorService _displayMonitorService = new();
    private readonly GlobalInputRecorder _recorder = new();
    private readonly GlobalHotKeyRegistration _stopHotKey = new();
    private readonly ProcessIntegrityService _integrityService = new();
    private readonly DispatcherTimer _integrityTimer;
    private readonly RecordingTestViewModel _viewModel;
    private HwndSource? _windowSource;
    private IntPtr _windowHandle;
    private bool _isCheckingIntegrity;
    private bool _isStopping;

    public RecordingTestWindow(RecordingTestViewModel viewModel)
    {
        _viewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
        InitializeComponent();
        DataContext = viewModel;
        _recorder.StopShortcutPressed += OnStopShortcutPressed;
        SourceInitialized += OnSourceInitialized;
        _integrityTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(400)
        };
        _integrityTimer.Tick += OnIntegrityTimerTick;
    }

    private void OnStartClick(object sender, RoutedEventArgs e)
    {
        try
        {
            _stopHotKey.Register(_windowHandle);
            _recorder.Start();
            _viewModel.SetRecording();
            _integrityTimer.Start();
        }
        catch (Exception exception)
        {
            _stopHotKey.Unregister();
            _viewModel.SetFailed(exception);
        }
    }

    private async void OnStopClick(object sender, RoutedEventArgs e)
    {
        await StopRecordingAsync();
    }

    private void OnStopShortcutPressed(object? sender, EventArgs e)
    {
        _ = Dispatcher.InvokeAsync(StopRecordingAsync);
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        _windowHandle = new WindowInteropHelper(this).Handle;
        _windowSource = HwndSource.FromHwnd(_windowHandle);
        _windowSource?.AddHook(OnWindowMessage);
    }

    private IntPtr OnWindowMessage(
        IntPtr windowHandle,
        int message,
        IntPtr parameter,
        IntPtr data,
        ref bool handled)
    {
        if (_stopHotKey.IsStopMessage(message, parameter))
        {
            handled = true;
            _ = Dispatcher.InvokeAsync(StopRecordingAsync);
        }

        return IntPtr.Zero;
    }

    private async void OnIntegrityTimerTick(object? sender, EventArgs e)
    {
        if (_isCheckingIntegrity || !_recorder.IsRecording)
        {
            return;
        }

        _isCheckingIntegrity = true;
        try
        {
            if (!_integrityService.TryGetHigherIntegrityForegroundProcess(out var process) ||
                process is null)
            {
                return;
            }

            _integrityTimer.Stop();
            await StopRecordingAsync();
            var choice = ShowPermissionBoundaryPrompt(process.ProcessName);
            if (choice == MessageBoxResult.Yes && ElevationService.RestartCurrentProcessElevated())
            {
                Application.Current.Shutdown();
            }
        }
        catch (Exception exception)
        {
            _viewModel.SetFailed(exception);
        }
        finally
        {
            _isCheckingIntegrity = false;
        }
    }

    private MessageBoxResult ShowPermissionBoundaryPrompt(string processName)
    {
        var wasTopmost = Topmost;
        try
        {
            if (WindowState == WindowState.Minimized)
            {
                WindowState = WindowState.Normal;
            }

            Topmost = true;
            Activate();
            Focus();
            return MessageBox.Show(
                this,
                _viewModel.FormatPermissionBoundaryMessage(processName),
                _viewModel.PermissionBoundaryTitle,
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);
        }
        finally
        {
            Topmost = wasTopmost;
        }
    }

    private async Task StopRecordingAsync()
    {
        if (_isStopping || !_recorder.IsRecording)
        {
            return;
        }

        _isStopping = true;

        try
        {
            var capture = await _recorder.StopAsync();
            var actions = _converter.Convert(
                capture.Events,
                new RecordingOptions(_viewModel.SelectedMode, _viewModel.SelectedPrecision),
                _displayMonitorService.GetMonitors());
            _viewModel.SetCompleted(
                capture.Events,
                capture.DroppedEventCount,
                actions);
        }
        catch (Exception exception)
        {
            _viewModel.SetFailed(exception);
        }
        finally
        {
            _integrityTimer.Stop();
            _stopHotKey.Unregister();
            _isStopping = false;
        }
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        SourceInitialized -= OnSourceInitialized;
        _integrityTimer.Stop();
        _integrityTimer.Tick -= OnIntegrityTimerTick;
        _windowSource?.RemoveHook(OnWindowMessage);
        _stopHotKey.Dispose();
        _recorder.StopShortcutPressed -= OnStopShortcutPressed;
        _recorder.DisposeAsync().AsTask().GetAwaiter().GetResult();
    }
}
