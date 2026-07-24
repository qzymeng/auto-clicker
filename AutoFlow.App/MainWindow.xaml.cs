using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using AutoFlow.App.Editor;
using AutoFlow.App.Presets;
using AutoFlow.App.Recording;
using AutoFlow.App.Scheduling;
using AutoFlow.App.Settings;
using AutoFlow.App.Tray;
using AutoFlow.App.HotKeys;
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
using AutoFlow.Core.HotKeys;
using AutoFlow.Storage.Scheduling;
using AutoFlow.Storage.Logging;
using AutoFlow.Storage.Paths;
using AutoFlow.Storage.Backup;
using AutoFlow.Infrastructure.Product;
using System.Diagnostics;

namespace AutoFlow.App;

public partial class MainWindow : Window
{
    public static readonly DependencyProperty IsNavCollapsedProperty =
        DependencyProperty.Register(
            nameof(IsNavCollapsed),
            typeof(bool),
            typeof(MainWindow),
            new PropertyMetadata(false));

    public bool IsNavCollapsed
    {
        get => (bool)GetValue(IsNavCollapsedProperty);
        set => SetValue(IsNavCollapsedProperty, value);
    }

    private bool _changingNavigation;
    private readonly WindowCloseCoordinator _closeCoordinator;
    private readonly ScheduleEngine? _scheduleEngine;
    private readonly SchedulePageViewModel _scheduleWorkspace;
    private readonly AppConfiguration _configuration;
    private readonly IConfigurationService _configurationService;
    private readonly IExecutionWorkflowService _executionWorkflowService;
    private readonly ITrayIconService? _trayIconService;
    private readonly IHotKeyRegistrationController _hotKeyController;
    private readonly PresetWorkspaceViewModel _presetWorkspace;
    private readonly ICoordinatePickerService _coordinatePickerService;
    private readonly IAutoFlowLogger _logger;
    private HwndSource? _windowSource;
    private bool _explicitExitRequested;
    private bool _trayNotificationShown;

    public MainWindow(
        ILocalizationService localizationService,
        IPresetRepository presetRepository,
        AppConfiguration configuration,
        IConfigurationService configurationService,
        IBootStartupService startupService,
        IAutoFlowLogger logger,
        ApplicationDataPaths dataPaths,
        bool startMinimizedToTray = false)
    {
        ArgumentNullException.ThrowIfNull(localizationService);
        ArgumentNullException.ThrowIfNull(presetRepository);
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        _configurationService = configurationService ?? throw new ArgumentNullException(nameof(configurationService));
        ArgumentNullException.ThrowIfNull(startupService);
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(dataPaths);
        _logger = logger;

        InitializeComponent();

        // Restore saved window position and size.
        RestoreWindowState();

        // Set window icon with all sizes from ICO file for proper taskbar display.
        try
        {
            var iconUri = new Uri("pack://application:,,,/Resources/app.ico", UriKind.Absolute);
            var streamInfo = System.Windows.Application.GetResourceStream(iconUri);
            if (streamInfo?.Stream is not null)
            {
                var decoder = new System.Windows.Media.Imaging.IconBitmapDecoder(
                    streamInfo.Stream,
                    System.Windows.Media.Imaging.BitmapCreateOptions.PreservePixelFormat,
                    System.Windows.Media.Imaging.BitmapCacheOption.OnLoad);
                Icon = decoder.Frames[^1]; // Use the largest frame (256x256)
                streamInfo.Stream.Dispose();
            }
        }
        catch
        {
            // Fall back to default icon if custom icon fails to load.
        }

        _closeCoordinator = new WindowCloseCoordinator(action =>
        {
            _ = Dispatcher.BeginInvoke(action);
        });
        var logDirectory = logger is LocalFileLogger localLogger
            ? System.IO.Path.GetDirectoryName(localLogger.TextLogPath)
            : null;
        var interactionService = new WpfPresetInteractionService(
            this,
            localizationService,
            logDirectory);
        var displayMonitorService = new DisplayMonitorService();
        var windowCatalogService = new WindowCatalogService();
        var coordinatePickerService = new OverlayCoordinatePickerService(
            this,
            displayMonitorService,
            localizationService,
            new NativeWindowBoundsService(),
            windowCatalogService);
        _coordinatePickerService = coordinatePickerService;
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
            configuration.HotKeys,
            displayMonitorService,
            windowCatalogService);
        _executionWorkflowService = new WpfExecutionWorkflowService(
            this,
            displayMonitorService,
            windowCatalogService,
            logger,
            localizationService,
            Dispatcher,
            configuration.Logs,
            executionsRoot: dataPaths.ExecutionsDirectory);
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

        var scheduleRepository = JsonScheduleRepository.Create(dataPaths);
        if (scheduleRepository.RecoveryBackupPath is not null)
        {
            logger.Log(
                LogLevel.Warning,
                "schedules.recovered",
                $"定时任务配置损坏，已隔离原文件：{scheduleRepository.RecoveryBackupPath}");
            _trayIconService?.ShowNotification(
                "Actorym 轻序 定时任务",
                "定时任务配置损坏，原文件已备份并加载空列表。",
                isError: true);
            if (!startMinimizedToTray)
            {
                var recoveryPath = scheduleRepository.RecoveryBackupPath;
                Loaded += (_, _) => MessageBox.Show(
                    this,
                    $"定时任务配置损坏，原文件已隔离到：\n{recoveryPath}\n\n本次已加载空调度列表。",
                    "定时任务配置已恢复",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
        }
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
            logger,
            windowCatalogService,
            new AutoFlow.Windows.Security.ProcessIntegrityService(),
            message => _trayIconService?.ShowNotification(
                "Actorym 轻序 定时任务",
                message,
                isError: true));
        _scheduleEngine = new ScheduleEngine(scheduleRepository, scheduleRunner, logger);
        _scheduleEngine.ScheduleProcessed += OnScheduleProcessed;
        _scheduleEngine.Start();

        _presetWorkspace = new PresetWorkspaceViewModel(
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
        _hotKeyController = new HotKeyRegistrationController();
        _hotKeyController.CommandPressed += OnHotKeyCommandPressed;
        var settingsWorkspace = new SettingsPageViewModel(
            configuration,
            configurationService,
            startupService,
            localizationService,
            _hotKeyController,
            ProductInformationService.Create(
                typeof(App).Assembly,
                dataPaths.Mode == ApplicationDataMode.Portable
                    ? localizationService.GetString("SettingsPortableMode")
                    : localizationService.GetString("SettingsLocalUserMode"),
                dataPaths.RootDirectory,
                dataPaths.LogsDirectory),
            new DataBackupService(
                dataPaths,
                typeof(App).Assembly.GetName().Version?.ToString(3) ?? "0.0.0"),
            text => Clipboard.SetText(text),
            directory => Process.Start(new ProcessStartInfo(
                "explorer.exe",
                $"\"{directory}\"")
            {
                UseShellExecute = true
            }));
        var logRepository = new AutoFlow.Storage.Logging.JsonExecutionLogRepository(
            dataPaths.ExecutionsDirectory);
        var logWorkspace = new AutoFlow.App.Logs.LogBrowserViewModel(
            logRepository,
            localizationService);
        DataContext = new MainViewModel(
            localizationService,
            _presetWorkspace,
            _scheduleWorkspace,
            settingsWorkspace,
            logWorkspace,
            isAdmin: App.IsRunningAsAdministrator());
        Closing += OnClosing;
        Closed += OnClosed;
        SourceInitialized += OnSourceInitialized;
        if (startMinimizedToTray && _trayIconService is not null)
        {
            Loaded += (_, _) => Dispatcher.BeginInvoke(HideToTray);
        }
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        var handle = new WindowInteropHelper(this).Handle;
        _windowSource = HwndSource.FromHwnd(handle);
        _windowSource?.AddHook(OnWindowMessage);
        StateChanged += OnWindowStateChanged;
        try
        {
            _hotKeyController.Initialize(handle, _configuration.HotKeys.Bindings);
        }
        catch (Exception exception)
        {
            _logger.Log(LogLevel.Error, "hotkeys.registration-failed", exception.Message, exception);
            _trayIconService?.ShowNotification("Actorym 轻序 快捷键", exception.Message, isError: true);
        }
    }

    // ======== Title Bar ========

    private void OnTitleBarMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2)
        {
            ToggleMaximize();
            return;
        }

        DragMove();
    }

    private void OnTitleBarMouseUp(object sender, MouseButtonEventArgs e)
    {
        // Single-click handled by DragMove in MouseDown; nothing needed here.
    }

    private void OnMinimizeClick(object sender, RoutedEventArgs e) =>
        WindowState = WindowState.Minimized;

    private void OnMaximizeClick(object sender, RoutedEventArgs e) =>
        ToggleMaximize();

    private void OnCloseClick(object sender, RoutedEventArgs e) =>
        Close();

    private void ToggleMaximize()
    {
        WindowState = WindowState == WindowState.Maximized
            ? WindowState.Normal
            : WindowState.Maximized;
    }

    private void OnWindowStateChanged(object? sender, EventArgs e)
    {
        if (MaximizeIcon is not null)
        {
            // Icon.WindowChrome.Restore / Icon.WindowChrome.Maximize
            var maximizeKey = WindowState == WindowState.Maximized
                ? "Icon.WindowChrome.Restore"
                : "Icon.WindowChrome.Maximize";
            MaximizeIcon.Data = TryFindResource(maximizeKey) as System.Windows.Media.Geometry;
        }
    }

    // ======== Navigation Toggle ========

    private void OnNavToggleClick(object sender, RoutedEventArgs e)
    {
        IsNavCollapsed = !IsNavCollapsed;
        ApplyNavigationState();
    }

    private void ApplyNavigationState()
    {
        if (IsNavCollapsed)
        {
            NavigationColumn.Width = new GridLength(64);
            NavToggleIcon.Data = TryFindResource("Icon.Navigation.Expand") as System.Windows.Media.Geometry;
        }
        else
        {
            NavigationColumn.Width = new GridLength(220);
            NavToggleIcon.Data = TryFindResource("Icon.Navigation.Collapse") as System.Windows.Media.Geometry;
        }
    }

    // ======== Window State Persistence ========

    private void RestoreWindowState()
    {
        var ws = _configuration.WindowState;

        if (ws.Left.HasValue && ws.Top.HasValue)
        {
            // Ensure the position is still on a connected screen.
            var width = ws.Width ?? Width;
            var height = ws.Height ?? Height;
            var rect = new System.Windows.Rect(ws.Left.Value, ws.Top.Value, width, height);
            var isVisible = System.Windows.Forms.Screen.AllScreens.Any(screen =>
                screen.WorkingArea.IntersectsWith(
                    new System.Drawing.Rectangle(
                        (int)rect.Left, (int)rect.Top,
                        (int)rect.Width, (int)rect.Height)));

            if (isVisible)
            {
                Left = ws.Left.Value;
                Top = ws.Top.Value;
            }
        }

        if (ws.Width is > 0)
        {
            Width = ws.Width.Value;
        }

        if (ws.Height is > 0)
        {
            Height = ws.Height.Value;
        }

        // Ensure window fits within the current monitor's working area.
        // This handles first launch (no saved state) and monitor changes.
        try
        {
            var screen = System.Windows.Forms.Screen.FromPoint(
                new System.Drawing.Point((int)Left + 100, (int)Top + 100));
            var workArea = screen.WorkingArea;
            var maxWidth = workArea.Width * 0.9;
            var maxHeight = workArea.Height * 0.9;

            if (Width > maxWidth)
            {
                Width = maxWidth;
            }

            if (Height > maxHeight)
            {
                Height = maxHeight;
            }
        }
        catch
        {
            // Fallback: keep the XAML default size.
        }

        if (ws.IsMaximized)
        {
            Loaded += (_, _) => WindowState = WindowState.Maximized;
        }

        if (ws.IsNavCollapsed)
        {
            IsNavCollapsed = true;
            ApplyNavigationState();
        }
    }

    private void SaveWindowState()
    {
        var ws = _configuration.WindowState;

        if (WindowState == WindowState.Maximized)
        {
            ws.Left = RestoreBounds.Left;
            ws.Top = RestoreBounds.Top;
            ws.Width = RestoreBounds.Width;
            ws.Height = RestoreBounds.Height;
            ws.IsMaximized = true;
        }
        else
        {
            ws.Left = Left;
            ws.Top = Top;
            ws.Width = Width;
            ws.Height = Height;
            ws.IsMaximized = false;
        }

        ws.IsNavCollapsed = IsNavCollapsed;

        _ = _configurationService.SaveAsync(_configuration);
    }

    private IntPtr OnWindowMessage(
        IntPtr windowHandle,
        int message,
        IntPtr parameter,
        IntPtr data,
        ref bool handled)
    {
        handled = _hotKeyController.ProcessMessage(message, parameter);
        return IntPtr.Zero;
    }

    private void OnHotKeyCommandPressed(object? sender, HotKeyCommand command) =>
        _ = Dispatcher.InvokeAsync(async () =>
        {
            if (command == HotKeyCommand.ConfirmCoordinate)
            {
                _coordinatePickerService.ConfirmCurrentPosition();
                return;
            }

            await _presetWorkspace.HandleHotKeyAsync(command);
        }).Task.Unwrap();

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
        SaveWindowState();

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
                // Check preset editor unsaved changes
                var canClose = await (viewModel.PresetWorkspace?.TryLeaveEditorAsync()
                    ?? Task.FromResult(true));
                if (!canClose)
                {
                    _explicitExitRequested = false;
                    return false;
                }

                // Check settings page unsaved changes
                if (viewModel.SettingsWorkspace is not null)
                {
                    canClose = await viewModel.SettingsWorkspace.ConfirmUnsavedChangesAsync();
                    if (!canClose)
                    {
                        _explicitExitRequested = false;
                        return false;
                    }
                }

                return true;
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
        _windowSource?.RemoveHook(OnWindowMessage);
        _windowSource = null;
        _hotKeyController.CommandPressed -= OnHotKeyCommandPressed;
        _hotKeyController.Dispose();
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
