using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using AutoFlow.App.Editor;
using AutoFlow.App.Presets;
using AutoFlow.App.Recording;
using AutoFlow.App.Scheduling;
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

    public MainWindow(
        ILocalizationService localizationService,
        IPresetRepository presetRepository,
        RecordingConfiguration recordingConfiguration,
        LogConfiguration logConfiguration,
        IAutoFlowLogger logger)
    {
        ArgumentNullException.ThrowIfNull(localizationService);
        ArgumentNullException.ThrowIfNull(presetRepository);
        ArgumentNullException.ThrowIfNull(recordingConfiguration);
        ArgumentNullException.ThrowIfNull(logConfiguration);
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
            recordingConfiguration,
            displayMonitorService,
            windowCatalogService);
        var executionWorkflowService = new WpfExecutionWorkflowService(
            this,
            displayMonitorService,
            windowCatalogService,
            logger,
            localizationService,
            Dispatcher,
            logConfiguration);

        var scheduleRepository = JsonScheduleRepository.CreateDefault();
        _scheduleWorkspace = new SchedulePageViewModel(
            scheduleRepository,
            presetRepository,
            localizationService,
            () => { });
        var scheduleRunner = new ScheduleRunnerService(
            presetRepository,
            executionWorkflowService,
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
            executionWorkflowService: executionWorkflowService);
        DataContext = new MainViewModel(localizationService, presetWorkspace, _scheduleWorkspace);
        Closing += OnClosing;
        Closed += OnClosed;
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
        if (_closeCoordinator.CanCloseImmediately ||
            DataContext is not MainViewModel viewModel)
        {
            return;
        }

        e.Cancel = true;
        await _closeCoordinator.RequestCloseAsync(
            () => viewModel.PresetWorkspace?.TryLeaveEditorAsync()
                ?? Task.FromResult(true),
            Close);
    }

    private void OnScheduleProcessed(object? sender, EventArgs e)
    {
        _ = Dispatcher.InvokeAsync(_scheduleWorkspace.RefreshAsync).Task.Unwrap();
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        if (_scheduleEngine is null)
        {
            return;
        }

        _scheduleEngine.ScheduleProcessed -= OnScheduleProcessed;
        _scheduleEngine.Dispose();
    }
}
