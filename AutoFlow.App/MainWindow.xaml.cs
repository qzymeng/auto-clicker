using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using AutoFlow.App.Editor;
using AutoFlow.App.Presets;
using AutoFlow.App.Recording;
using AutoFlow.App.Scheduling;
using AutoFlow.App.Settings;
using AutoFlow.App.Tray;
using AutoFlow.App.ViewModels;
using AutoFlow.Core.Configuration;
using AutoFlow.Core.Automation.Presets;
using AutoFlow.Core.Localization;
using AutoFlow.Core.Scheduling;
using AutoFlow.Windows.Displays;
using AutoFlow.App.WindowTargets;
using AutoFlow.Windows.Windows;
using AutoFlow.App.Editor.Visualization;
using AutoFlow.App.Execution;
using AutoFlow.Core.Logging;
using AutoFlow.Storage.Scheduling;

namespace AutoFlow.App;

public partial class MainWindow : Window
{
    private bool _changingNavigation;
    private readonly WindowCloseCoordinator _closeCoordinator;
    private readonly ScheduleEngine? _scheduleEngine;
    private readonly SchedulePageViewModel _scheduleWorkspace;
    private readonly AppConfiguration _configuration;
    private readonly IExecutionWorkflowService _executionWorkflowService;
    private readonly ITrayIconService? _trayIconService;
    private bool _explicitExitRequested;
    private bool _trayNotificationShown;

    public MainWindow(
        ILocalizationService localizationService,
        IPresetRepository presetRepository,
        AppConfiguration configuration,
        IConfigurationService configurationService,
        IBootStartupService startupService,
        IAutoFlowLogger logger,
        bool startMinimizedToTray = false)
    {
        ArgumentNullException.ThrowIfNull(localizationService);
        ArgumentNullException.ThrowIfNull(presetRepository);
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        ArgumentNullException.ThrowIfNull(configurationService);
        ArgumentNullException.ThrowIfNull(startupService);
        ArgumentNullException.ThrowIfNull(logger);

        InitializeComponent();
        _closeCoordinator = new WindowCloseCoordinator(action =>
        {
            _ = Dispatcher.BeginInvoke(action);
        });
        var interactionService = new WpfPresetInteractionService(this, localizationService);
        var displayMonitorService = new DisplayMonitorService();
        var windowCatalogService = new WindowCatalogService();
        var coordinatePickerService = new OverlayCoordinatePickerService(
            this,
            displayMonitorService,
            localizationService,
            new NativeWindowBoundsService(),
            windowCatalogService);
        var coordinateVisualizationService = new WpfActionCoordinateVisualizationService(
            this,
            displayMonitorService,
            windowCatalogService,
            localizationService,
            new NativeWindowBoundsService());
        var windowTargetPickerService = new WpfWindowTargetPickerService(
            this,
            windowCatalogService,
            displayMonitorService,
            coordinatePickerService,
            localizationService);
        var recordingWorkflowService = new WpfRecordingWorkflowService(
            this,
            localizationService,
            configuration.Recording,
            displayMonitorService,
            windowCatalogService);
        _executionWorkflowService = new WpfExecutionWorkflowService(
            this,
            displayMonitorService,
            windowCatalogService,
            logger,
            localizationService,
            Dispatcher,
            configuration.Logs);
        _executionWorkflowService.SnapshotChanged += OnExecutionSnapshotChanged;

        try
        {
            _trayIconService = new NotifyIconTrayService(localizationService);
            SubscribeTrayEvents(_trayIconService);
        }
        catch (Exception exception)
        {
            logger.Log(
                LogLevel.Error,
                "tray.initialization-failed",
                $"系统托盘初始化失败：{exception.Message}",
                exception);
        }

        var scheduleRepository = JsonScheduleRepository.CreateDefault();
        _scheduleWorkspace = new SchedulePageViewModel(
            scheduleRepository,
            presetRepository,
            localizationService,
            () => { });
        var scheduleRunner = new ScheduleRunnerService(
            presetRepository,
            _executionWorkflowService,
            async (presetId, presetName, reason) =>
            {
                var result = MessageBox.Show(
                    this,
                    string.Format(
                        System.Globalization.CultureInfo.CurrentCulture,
                        localizationService.GetString("ScheduleConflictMessage"),
                        presetName),
                    localizationService.GetString("ScheduleConflictTitle"),
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);
                return result == MessageBoxResult.Yes;
            },
            operation => Dispatcher.InvokeAsync(operation).Task.Unwrap(),
            logger);
        _scheduleEngine = new ScheduleEngine(scheduleRepository, scheduleRunner, logger);
        _scheduleEngine.ScheduleProcessed += OnScheduleProcessed;
        _scheduleEngine.Start();

        var presetWorkspace = new PresetWorkspaceViewModel(
            presetRepository,
            localizationService,
            interactionService,
            coordinatePickerService,
            recordingWorkflowService: recordingWorkflowService,
            windowTargetPickerService: windowTargetPickerService,
            displayMonitorService: displayMonitorService,
            windowCatalogService: windowCatalogService,
            coordinateVisualizationService: coordinateVisualizationService,
            executionWorkflowService: _executionWorkflowService);
        var settingsWorkspace = new SettingsPageViewModel(
            configuration,
            configurationService,
            startupService,
            localizationService);
        DataContext = new MainViewModel(
            localizationService,
            presetWorkspace,
            _scheduleWorkspace,
            settingsWorkspace);
        Closing += OnClosing;
        Closed += OnClosed;
        if (startMinimizedToTray && _trayIconService is not null)
        {
            Loaded += (_, _) => Dispatcher.BeginInvoke(HideToTray);
        }
    }

    private async void OnNavigationSelectionChanged(
        object sender,
        SelectionChangedEventArgs e)
    {
        if (_changingNavigation ||
            DataContext is not MainViewModel viewModel ||
            NavigationList.SelectedItem is not NavigationItem requestedItem)
        {
            return;
        }

        _changingNavigation = true;

        try
        {
            if (!await viewModel.NavigateAsync(requestedItem))
            {
                NavigationList.SelectedItem = viewModel.SelectedNavigationItem;
            }
        }
        finally
        {
            _changingNavigation = false;
        }
    }

    private async void OnClosing(object? sender, CancelEventArgs e)
    {
        if (_trayIconService is not null &&
            WindowClosePolicy.Decide(_configuration.CloseBehavior, _explicitExitRequested) ==
            WindowCloseAction.HideToTray)
        {
            e.Cancel = true;
            HideToTray();
            return;
        }

        if (_closeCoordinator.CanCloseImmediately ||
            DataContext is not MainViewModel viewModel)
        {
            return;
        }

        e.Cancel = true;
        await _closeCoordinator.RequestCloseAsync(
            async () =>
            {
                var canClose = await (viewModel.PresetWorkspace?.TryLeaveEditorAsync()
                    ?? Task.FromResult(true));
                if (!canClose)
                {
                    _explicitExitRequested = false;
                }

                return canClose;
            },
            Close);
    }

    private void OnScheduleProcessed(object? sender, EventArgs e)
    {
        _ = Dispatcher.InvokeAsync(_scheduleWorkspace.RefreshAsync).Task.Unwrap();
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        if (_scheduleEngine is not null)
        {
            _scheduleEngine.ScheduleProcessed -= OnScheduleProcessed;
            _scheduleEngine.Dispose();
        }

        _executionWorkflowService.SnapshotChanged -= OnExecutionSnapshotChanged;
        if (_trayIconService is not null)
        {
            UnsubscribeTrayEvents(_trayIconService);
            _trayIconService.Dispose();
        }
    }

    private void SubscribeTrayEvents(ITrayIconService trayIconService)
    {
        trayIconService.OpenRequested += OnTrayOpenRequested;
        trayIconService.PauseRequested += OnTrayPauseRequested;
        trayIconService.ResumeRequested += OnTrayResumeRequested;
        trayIconService.StopRequested += OnTrayStopRequested;
        trayIconService.ExitRequested += OnTrayExitRequested;
    }

    private void UnsubscribeTrayEvents(ITrayIconService trayIconService)
    {
        trayIconService.OpenRequested -= OnTrayOpenRequested;
        trayIconService.PauseRequested -= OnTrayPauseRequested;
        trayIconService.ResumeRequested -= OnTrayResumeRequested;
        trayIconService.StopRequested -= OnTrayStopRequested;
        trayIconService.ExitRequested -= OnTrayExitRequested;
    }

    private void OnTrayOpenRequested(object? sender, EventArgs e) =>
        _ = Dispatcher.BeginInvoke(ShowFromTray);

    private void OnTrayPauseRequested(object? sender, EventArgs e) =>
        _ = Dispatcher.BeginInvoke(() => TryControl(_executionWorkflowService.Pause));

    private void OnTrayResumeRequested(object? sender, EventArgs e) =>
        _ = Dispatcher.BeginInvoke(() => TryControl(_executionWorkflowService.Resume));

    private void OnTrayStopRequested(object? sender, EventArgs e) =>
        _ = Dispatcher.BeginInvoke(async () => await _executionWorkflowService.StopAsync());

    private void OnTrayExitRequested(object? sender, EventArgs e) =>
        _ = Dispatcher.BeginInvoke(() =>
        {
            _explicitExitRequested = true;
            Close();
        });

    private void OnExecutionSnapshotChanged(object? sender, AutoFlow.Core.Execution.ExecutionSnapshot snapshot) =>
        _ = Dispatcher.BeginInvoke(() =>
            _trayIconService?.UpdateMenuState(TrayMenuState.FromExecutionState(snapshot.State)));

    private void HideToTray()
    {
        Hide();
        if (!_trayNotificationShown)
        {
            _trayNotificationShown = true;
            _trayIconService?.ShowMinimizedNotification();
        }
    }

    private void ShowFromTray()
    {
        Show();
        if (WindowState == WindowState.Minimized)
        {
            WindowState = WindowState.Normal;
        }

        Activate();
    }

    private static void TryControl(Action action)
    {
        try
        {
            action();
        }
        catch (InvalidOperationException)
        {
            // 执行状态可能在托盘菜单点击前已经变化。
        }
    }
}
