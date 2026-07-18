using System.ComponentModel;
using System.Windows;
using AutoFlow.Core.Automation.Models;
using AutoFlow.Core.Execution;
using AutoFlow.Core.Input;
using AutoFlow.Core.Localization;
using AutoFlow.Core.Logging;
using AutoFlow.Windows.Execution;
using AutoFlow.Windows.Input;

namespace AutoFlow.App.Diagnostics;

public partial class ExecutionTestWindow : Window
{
    private const string MouseTargetId = "execution-mouse-target";
    private const string TextTargetId = "execution-text-target";
    private readonly AutomationExecutionEngine _engine;
    private readonly ExecutionTestViewModel _viewModel;
    private Task<ExecutionResult>? _runningTask;
    private bool _allowClose;

    public ExecutionTestWindow(
        ILocalizationService localizationService,
        IAutoFlowLogger logger)
    {
        ArgumentNullException.ThrowIfNull(localizationService);
        ArgumentNullException.ThrowIfNull(logger);

        InitializeComponent();
        _viewModel = new ExecutionTestViewModel(localizationService);
        DataContext = _viewModel;

        var resolver = new ControlTargetPositionResolver(
            new Dictionary<string, FrameworkElement>
            {
                [MouseTargetId] = ExecutionMouseTarget,
                [TextTargetId] = ExecutionTextTarget
            });
        var mouseInput = new MouseInputService();
        var keyboardInput = new KeyboardInputService();
        var textInput = new TextInputService();
        var registry = new ActionExecutorRegistry(
        [
            new MouseActionExecutor(mouseInput, resolver),
            new KeyboardActionExecutor(keyboardInput),
            new TextInputActionExecutor(textInput),
            new DelayActionExecutor()
        ]);
        _engine = new AutomationExecutionEngine(registry, logger: logger);
        _engine.SnapshotChanged += OnSnapshotChanged;
    }

    protected override async void OnClosing(CancelEventArgs e)
    {
        if (!_allowClose && _runningTask is { IsCompleted: false })
        {
            e.Cancel = true;

            try
            {
                await _engine.StopAsync();
            }
            finally
            {
                _allowClose = true;
                Close();
            }

            return;
        }

        _engine.SnapshotChanged -= OnSnapshotChanged;
        base.OnClosing(e);
    }

    private async void OnStartClick(object sender, RoutedEventArgs e)
    {
        await StartExecutionAsync(startPaused: false);
    }

    private async void OnStartPausedClick(object sender, RoutedEventArgs e)
    {
        await StartExecutionAsync(startPaused: true);
    }

    private void OnPauseClick(object sender, RoutedEventArgs e)
    {
        RunControlAction(_engine.Pause);
    }

    private void OnResumeClick(object sender, RoutedEventArgs e)
    {
        RunControlAction(_engine.Resume);
    }

    private void OnStepClick(object sender, RoutedEventArgs e)
    {
        RunControlAction(_engine.Step);
    }

    private async void OnStopClick(object sender, RoutedEventArgs e)
    {
        try
        {
            await _engine.StopAsync();
        }
        catch (Exception exception)
        {
            _viewModel.SetControlError(exception);
        }
    }

    private void OnMouseTargetClick(object sender, RoutedEventArgs e)
    {
        _viewModel.RecordTargetClick();
    }

    private async Task StartExecutionAsync(bool startPaused)
    {
        try
        {
            ExecutionTextTarget.Clear();
            _viewModel.Reset();
            var preset = CreateSafePreset();
            _runningTask = _engine.StartAsync(
                preset,
                new ExecutionRunOptions { StartPaused = startPaused });
            var result = await _runningTask;
            _viewModel.SetResult(result, ExecutionTextTarget.Text);
        }
        catch (Exception exception)
        {
            _viewModel.SetControlError(exception);
        }
    }

    private AutomationPreset CreateSafePreset()
    {
        return new AutomationPreset
        {
            Name = _viewModel.GetActionName("ExecutionTestPresetName"),
            Actions =
            [
                new MouseAction
                {
                    Name = _viewModel.GetActionName("ExecutionTestClickActionName"),
                    Operation = MouseOperation.Click,
                    Button = AutomationMouseButton.Left,
                    Target = CreateDiagnosticTarget(MouseTargetId),
                    BeforeWait = new WaitConfiguration
                    {
                        Mode = WaitMode.Fixed,
                        DurationMs = 1500
                    }
                },
                new MouseAction
                {
                    Name = _viewModel.GetActionName("ExecutionTestFocusActionName"),
                    Operation = MouseOperation.Click,
                    Button = AutomationMouseButton.Left,
                    Target = CreateDiagnosticTarget(TextTargetId),
                    AfterWait = new WaitConfiguration
                    {
                        Mode = WaitMode.Fixed,
                        DurationMs = 250
                    }
                },
                new TextInputAction
                {
                    Name = _viewModel.GetActionName("ExecutionTestTextActionName"),
                    Text = _viewModel.ExpectedText
                },
                new DelayAction
                {
                    Name = _viewModel.GetActionName("ExecutionTestDelayActionName"),
                    DurationMs = 1000
                }
            ]
        };
    }

    private static TargetPosition CreateDiagnosticTarget(string targetId)
    {
        return new TargetPosition
        {
            MonitorDeviceName = targetId,
            X = 0,
            Y = 0,
            RecordedWidth = 1,
            RecordedHeight = 1,
            DpiX = 96,
            DpiY = 96
        };
    }

    private void OnSnapshotChanged(object? sender, ExecutionSnapshot snapshot)
    {
        if (Dispatcher.HasShutdownStarted)
        {
            return;
        }

        Dispatcher.BeginInvoke(() => _viewModel.UpdateSnapshot(snapshot));
    }

    private void RunControlAction(Action action)
    {
        try
        {
            action();
        }
        catch (Exception exception)
        {
            _viewModel.SetControlError(exception);
        }
    }
}
