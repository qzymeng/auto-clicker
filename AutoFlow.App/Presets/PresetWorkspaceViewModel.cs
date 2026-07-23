using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Windows.Input;
using AutoFlow.App.Editor;
using AutoFlow.App.Recording;
using AutoFlow.App.Settings;
using AutoFlow.App.ViewModels;
using AutoFlow.App.WindowTargets;
using AutoFlow.App.Editor.Visualization;
using AutoFlow.App.Execution;
using AutoFlow.Core.Automation.Models;
using AutoFlow.Core.Automation.Presets;
using AutoFlow.Core.Localization;
using AutoFlow.Core.Displays;
using AutoFlow.Core.Windows;
using AutoFlow.Core.Execution;
using AutoFlow.Core.HotKeys;
using AutoFlow.Core.Execution.Preflight;
using AutoFlow.Windows.Security;
using AutoFlow.Core.Automation.Validation;

namespace AutoFlow.App.Presets;

public sealed class PresetWorkspaceViewModel : ObservableObject
{
    private readonly ICoordinatePickerService? _coordinatePickerService;
    private readonly IPresetInteractionService _interactionService;
    private readonly ILocalizationService _localizationService;
    private readonly IPresetRepository _repository;
    private readonly IRecordingWorkflowService? _recordingWorkflowService;
    private readonly IWindowTargetPickerService? _windowTargetPickerService;
    private readonly IDisplayMonitorService? _displayMonitorService;
    private readonly IWindowCatalogService? _windowCatalogService;
    private readonly IActionCoordinateVisualizationService? _coordinateVisualizationService;
    private readonly IExecutionWorkflowService? _executionWorkflowService;
    private readonly TimeProvider _timeProvider;
    private ActionEditorViewModel? _editor;
    private string _statusMessage = string.Empty;
    private ExecutionSnapshot _executionSnapshot = new(
        null, ExecutionState.Idle, 0, 0, 0, null, TimeSpan.Zero);
    private string _executionNotice = string.Empty;
    private string _searchText = string.Empty;
    private PresetSortOption _sortOption = PresetSortOption.NameAsc;
    private string _selectedCategory = string.Empty;
    private IReadOnlyList<PresetSummary> _allPresets = Array.Empty<PresetSummary>();

    public PresetWorkspaceViewModel(
        IPresetRepository repository,
        ILocalizationService localizationService,
        IPresetInteractionService interactionService,
        ICoordinatePickerService? coordinatePickerService = null,
        TimeProvider? timeProvider = null,
        IRecordingWorkflowService? recordingWorkflowService = null,
        IWindowTargetPickerService? windowTargetPickerService = null,
        IDisplayMonitorService? displayMonitorService = null,
        IWindowCatalogService? windowCatalogService = null,
        IActionCoordinateVisualizationService? coordinateVisualizationService = null,
        IExecutionWorkflowService? executionWorkflowService = null)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _localizationService = localizationService
            ?? throw new ArgumentNullException(nameof(localizationService));
        _interactionService = interactionService
            ?? throw new ArgumentNullException(nameof(interactionService));
        _coordinatePickerService = coordinatePickerService;
        _recordingWorkflowService = recordingWorkflowService;
        _windowTargetPickerService = windowTargetPickerService;
        _displayMonitorService = displayMonitorService;
        _windowCatalogService = windowCatalogService;
        _coordinateVisualizationService = coordinateVisualizationService;
        _executionWorkflowService = executionWorkflowService;
        if (_executionWorkflowService is not null)
        {
            _executionWorkflowService.SnapshotChanged += OnExecutionSnapshotChanged;
            _executionSnapshot = _executionWorkflowService.Snapshot;
        }
        _timeProvider = timeProvider ?? TimeProvider.System;

        LibraryHeading = Get("PresetLibraryHeading");
        LibraryDescription = Get("PresetLibraryDescription");
        NewPresetButtonText = Get("PresetNewButton");
        ImportPresetButtonText = Get("PresetImportButton");
        RunPresetToolTip = Get("PresetRunToolTip");
        DeletePresetToolTip = Get("PresetDeleteButton");
        SearchPlaceholder = Get("PresetSearchPlaceholder");
        SortOptions =
        [
            new(PresetSortOption.NameAsc, Get("PresetSortNameAsc")),
            new(PresetSortOption.NameDesc, Get("PresetSortNameDesc")),
            new(PresetSortOption.CreatedDesc, Get("PresetSortCreatedDesc")),
            new(PresetSortOption.CreatedAsc, Get("PresetSortCreatedAsc")),
            new(PresetSortOption.UpdatedDesc, Get("PresetSortUpdatedDesc")),
            new(PresetSortOption.UpdatedAsc, Get("PresetSortUpdatedAsc"))
        ];
        EmptyLibraryText = Get("PresetLibraryEmpty");
        EmptyLibraryTitle = Get("PresetLibraryEmptyTitle");
        BackButtonText = Get("PresetBackButton");
        SaveButtonText = Get("PresetSaveButton");
        ExportButtonText = Get("PresetExportButton");
        PresetNameLabel = Get("PresetNameLabel");
        PresetDescriptionLabel = Get("PresetDescriptionLabel");
        UnsavedIndicatorText = Get("PresetUnsavedIndicator");
        RecordButtonText = Get("RecordingStartButton");
        StartExecutionButtonText = Get("ExecutionStartButton");
        PauseExecutionButtonText = Get("ExecutionPauseButton");
        ResumeExecutionButtonText = Get("ExecutionResumeButton");
        StepExecutionButtonText = Get("ExecutionStepButton");
        StopExecutionButtonText = Get("ExecutionStopButton");

        RefreshCommand = new AsyncRelayCommand(RefreshAsync);
        CreateNewCommand = new AsyncRelayCommand(CreateNewAsync);
        ImportCommand = new AsyncRelayCommand(ImportAsync);
        OpenPresetCommand = new AsyncRelayCommand<PresetListItemViewModel>(
            item => OpenPresetAsync(item.Summary));
        RunPresetCommand = new AsyncRelayCommand<PresetListItemViewModel>(
            item => RunPresetFromListAsync(item));
        SaveCommand = new AsyncRelayCommand(async () => await SaveCurrentAsync());
        ExportCommand = new AsyncRelayCommand(ExportCurrentAsync);
        BackCommand = new AsyncRelayCommand(async () => await TryLeaveEditorAsync());
        RecordCommand = new AsyncRelayCommand(RecordCurrentAsync);
        StartExecutionCommand = new AsyncRelayCommand(StartExecutionAsync);
        PauseExecutionCommand = new RelayCommand(() => RunExecutionControl(
            () => _executionWorkflowService?.Pause()));
        ResumeExecutionCommand = new RelayCommand(() => RunExecutionControl(
            () => _executionWorkflowService?.Resume()));
        StepExecutionCommand = new RelayCommand(() => RunExecutionControl(
            () => _executionWorkflowService?.Step()));
        StopExecutionCommand = new AsyncRelayCommand(StopExecutionAsync);
        localizationService.CultureChanged += OnCultureChanged;
    }

    public ObservableCollection<PresetListItemViewModel> Presets { get; } = [];

    public ObservableCollection<string> CatalogIssues { get; } = [];

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value))
            {
                ApplyFilterAndSort();
            }
        }
    }

    public PresetSortOption SortOption
    {
        get => _sortOption;
        set
        {
            if (SetProperty(ref _sortOption, value))
            {
                ApplyFilterAndSort();
            }
        }
    }

    public string SelectedCategory
    {
        get => _selectedCategory;
        set
        {
            if (SetProperty(ref _selectedCategory, value))
            {
                ApplyFilterAndSort();
            }
        }
    }

    public ObservableCollection<string> AvailableCategories { get; } = [];

    public IReadOnlyList<SettingOption<PresetSortOption>> SortOptions { get; private set; } = [];

    public ActionEditorViewModel? Editor
    {
        get => _editor;
        private set
        {
            if (ReferenceEquals(_editor, value))
            {
                return;
            }

            if (_editor is not null)
            {
                _editor.PropertyChanged -= OnEditorPropertyChanged;
            }

            _editor = value;

            if (_editor is not null)
            {
                _editor.PropertyChanged += OnEditorPropertyChanged;
            }

            OnPropertyChanged();
            OnPropertyChanged(nameof(IsEditing));
            OnPropertyChanged(nameof(IsEditorDirty));
        }
    }

    public bool IsEditing => Editor is not null;

    public bool IsEditorDirty => Editor?.IsDirty == true;

    public bool HasPresets => Presets.Count > 0;

    public bool HasCatalogIssues => CatalogIssues.Count > 0;

    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    public string LibraryHeading { get; private set; }

    public string LibraryDescription { get; private set; }

    public string NewPresetButtonText { get; private set; }

    public string ImportPresetButtonText { get; private set; }

    public string EmptyLibraryText { get; private set; }

    public string EmptyLibraryTitle { get; private set; }

    public string RunPresetToolTip { get; private set; }

    public string DeletePresetToolTip { get; private set; }

    public string SearchPlaceholder { get; private set; }

    public string BackButtonText { get; private set; }

    public string SaveButtonText { get; private set; }

    public string ExportButtonText { get; private set; }

    public string PresetNameLabel { get; private set; }

    public string PresetDescriptionLabel { get; private set; }

    public string UnsavedIndicatorText { get; private set; }

    public string RecordButtonText { get; private set; }

    public string StartExecutionButtonText { get; private set; }

    public string PauseExecutionButtonText { get; private set; }

    public string ResumeExecutionButtonText { get; private set; }

    public string StepExecutionButtonText { get; private set; }

    public string StopExecutionButtonText { get; private set; }

    public bool ShowsExecutionPanel => _executionWorkflowService is not null;

    public bool CanStartExecution => ShowsExecutionPanel && !IsExecutionActive;

    public bool CanPauseExecution => _executionSnapshot.State == ExecutionState.Running;

    public bool CanResumeExecution => _executionSnapshot.State == ExecutionState.Paused;

    public bool CanStepExecution => _executionSnapshot.State == ExecutionState.Paused;

    public bool CanStopExecution => IsExecutionActive;

    public bool CanEditPreset => !IsExecutionActive;

    public bool IsExecutionActive => _executionSnapshot.State is
        ExecutionState.Starting or ExecutionState.Running or ExecutionState.Paused or
        ExecutionState.WaitingForTarget or ExecutionState.Stopping;

    public string ExecutionStateText => string.Format(
        CultureInfo.CurrentCulture,
        Get("ExecutionStateDisplayFormat"),
        Get($"ExecutionState{_executionSnapshot.State}"));

    public string ExecutionProgressText => string.Format(
        CultureInfo.CurrentCulture,
        Get("ExecutionProgressFormat"),
        _executionSnapshot.CurrentActionIndex,
        _executionSnapshot.TotalActionCount);

    public string ExecutionActionText => string.Format(
        CultureInfo.CurrentCulture,
        Get("ExecutionCurrentActionFormat"),
        string.IsNullOrWhiteSpace(_executionSnapshot.CurrentActionName)
            ? Get("ExecutionNoCurrentAction")
            : _executionSnapshot.CurrentActionName);

    public string ExecutionLoopText => string.Format(
        CultureInfo.CurrentCulture,
        Get("ExecutionLoopFormat"),
        _executionSnapshot.CurrentLoopIndex);

    public string ExecutionElapsedText => string.Format(
        CultureInfo.CurrentCulture,
        Get("ExecutionElapsedFormat"),
        _executionSnapshot.Elapsed.ToString(@"hh\:mm\:ss", CultureInfo.InvariantCulture));

    public string ExecutionNotice => !string.IsNullOrWhiteSpace(_executionSnapshot.StatusMessage)
        ? _executionSnapshot.StatusMessage
        : _executionNotice;

    public string TaskStatusText => IsExecutionActive
        ? string.Format(
            CultureInfo.CurrentCulture,
            Get("TaskStatusExecutionFormat"),
            Get($"ExecutionState{_executionSnapshot.State}"),
            string.IsNullOrWhiteSpace(_executionSnapshot.CurrentActionName)
                ? Get("ExecutionNoCurrentAction")
                : _executionSnapshot.CurrentActionName)
        : Get("TaskStatusIdle");

    public ICommand RefreshCommand { get; }

    public ICommand CreateNewCommand { get; }

    public ICommand ImportCommand { get; }

    public ICommand OpenPresetCommand { get; }

    public ICommand RunPresetCommand { get; }

    public ICommand SaveCommand { get; }

    public ICommand ExportCommand { get; }

    public ICommand BackCommand { get; }

    public ICommand RecordCommand { get; }

    public ICommand StartExecutionCommand { get; }

    public ICommand PauseExecutionCommand { get; }

    public ICommand ResumeExecutionCommand { get; }

    public ICommand StepExecutionCommand { get; }

    public ICommand StopExecutionCommand { get; }

    public async Task RefreshAsync()
    {
        try
        {
            var result = await _repository.ListAsync();
            _allPresets = result.Presets;
            ApplyFilterAndSort();

            CatalogIssues.Clear();

            foreach (var issue in result.Issues)
            {
                CatalogIssues.Add(string.Format(
                    CultureInfo.CurrentCulture,
                    Get("PresetCatalogIssueFormat"),
                    Path.GetFileName(issue.FilePath),
                    issue.Message));
            }

            NotifyCatalogChanged();
        }
        catch (Exception exception)
        {
            _interactionService.ShowError(string.Format(
                CultureInfo.CurrentCulture,
                Get("PresetListFailedFormat"),
                exception.Message));
        }
    }

    private void ApplyFilterAndSort()
    {
        // Update available categories.
        var categories = _allPresets
            .Select(p => p.Category)
            .Where(c => !string.IsNullOrWhiteSpace(c))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(c => c, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var allCategoryLabel = Get("PresetCategoryAll");
        AvailableCategories.Clear();
        AvailableCategories.Add(allCategoryLabel);

        foreach (var category in categories)
        {
            AvailableCategories.Add(category);
        }

        // Apply filters.
        var filtered = _allPresets.AsEnumerable();

        if (!string.IsNullOrWhiteSpace(_searchText))
        {
            filtered = filtered.Where(p =>
                p.Name.Contains(_searchText, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(_selectedCategory) &&
            !string.Equals(_selectedCategory, allCategoryLabel, StringComparison.OrdinalIgnoreCase))
        {
            filtered = filtered.Where(p =>
                string.Equals(p.Category, _selectedCategory, StringComparison.OrdinalIgnoreCase));
        }

        // Apply sort.
        var sorted = _sortOption switch
        {
            PresetSortOption.NameAsc => filtered.OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase),
            PresetSortOption.NameDesc => filtered.OrderByDescending(p => p.Name, StringComparer.OrdinalIgnoreCase),
            PresetSortOption.CreatedDesc => filtered.OrderByDescending(p => p.CreatedAtUtc),
            PresetSortOption.CreatedAsc => filtered.OrderBy(p => p.CreatedAtUtc),
            PresetSortOption.UpdatedDesc => filtered.OrderByDescending(p => p.UpdatedAtUtc),
            PresetSortOption.UpdatedAsc => filtered.OrderBy(p => p.UpdatedAtUtc),
            _ => filtered.OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase)
        };

        Presets.Clear();

        foreach (var preset in sorted)
        {
            Presets.Add(new PresetListItemViewModel(
                preset,
                Get("PresetNoDescription"),
                Get("PresetUpdatedFormat"),
                Get("PresetCreatedFormat"),
                CultureInfo.GetCultureInfo(_localizationService.CurrentCultureName),
                TimeZoneInfo.Local,
                DeletePresetAsync));
        }
    }

    public Task CreateNewAsync()
    {
        var input = _interactionService.RequestNewPreset();

        if (input is null)
        {
            return Task.CompletedTask;
        }

        if (string.IsNullOrWhiteSpace(input.Name))
        {
            _interactionService.ShowError(Get("PresetNameRequired"));
            return Task.CompletedTask;
        }

        var now = _timeProvider.GetUtcNow();
        var preset = new AutomationPreset
        {
            Name = input.Name.Trim(),
            Description = string.IsNullOrWhiteSpace(input.Description)
                ? null
                : input.Description.Trim(),
            Category = string.IsNullOrWhiteSpace(input.Category)
                ? string.Empty
                : input.Category.Trim(),
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
        Editor = CreateEditor(preset);
        Editor.MarkUnsaved();
        StatusMessage = string.Empty;
        return Task.CompletedTask;
    }

    public async Task OpenPresetAsync(PresetSummary summary)
    {
        ArgumentNullException.ThrowIfNull(summary);

        if (Editor is not null && !await TryLeaveEditorAsync())
        {
            return;
        }

        try
        {
            var preset = await _repository.LoadAsync(summary.Id);
            Editor = CreateEditor(preset);
            StatusMessage = string.Empty;
        }
        catch (Exception exception)
        {
            _interactionService.ShowError(string.Format(
                CultureInfo.CurrentCulture,
                Get("PresetOpenFailedFormat"),
                exception.Message));
        }
    }

    public async Task<bool> SaveCurrentAsync()
    {
        if (Editor is null)
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(Editor.PresetName) || Editor.HasValidationErrors)
        {
            _interactionService.ShowError(Get("PresetCannotSaveInvalid"));
            return false;
        }

        try
        {
            CaptureDisplayEnvironment(Editor.Preset);
            await _repository.SaveAsync(Editor.Preset);
            Editor.MarkSaved();
            OnPropertyChanged(nameof(IsEditorDirty));
            StatusMessage = Get("PresetSavedStatus");
            await RefreshAsync();
            return true;
        }
        catch (Exception exception)
        {
            _interactionService.ShowError(string.Format(
                CultureInfo.CurrentCulture,
                Get("PresetSaveFailedFormat"),
                exception.Message));
            return false;
        }
    }

    public async Task<bool> TryLeaveEditorAsync()
    {
        if (Editor is null)
        {
            return true;
        }

        if (_executionWorkflowService?.IsActive == true)
        {
            await _executionWorkflowService.StopAsync();
        }

        if (Editor.IsDirty)
        {
            var choice = _interactionService.ConfirmUnsavedChanges(Editor.PresetName);

            if (choice == UnsavedChangesChoice.Cancel)
            {
                return false;
            }

            if (choice == UnsavedChangesChoice.Save && !await SaveCurrentAsync())
            {
                return false;
            }
        }

        Editor = null;
        StatusMessage = string.Empty;
        return true;
    }

    public async Task ImportAsync()
    {
        var path = _interactionService.SelectImportFile();

        if (path is null)
        {
            return;
        }

        try
        {
            var preset = await _repository.ReadExternalAsync(path);
            var resolution = PresetImportConflictResolution.Cancel;

            if (await _repository.ExistsAsync(preset.Id))
            {
                resolution = _interactionService.ConfirmImportConflict(preset.Name);
            }

            var result = await _repository.ImportAsync(preset, resolution);

            if (result.Outcome == PresetImportOutcome.Cancelled)
            {
                return;
            }

            await RefreshAsync();
            StatusMessage = Get("PresetImportedStatus");
            _interactionService.ShowInformation(StatusMessage);
        }
        catch (Exception exception)
        {
            _interactionService.ShowError(string.Format(
                CultureInfo.CurrentCulture,
                Get("PresetImportFailedFormat"),
                exception.Message));
        }
    }

    public async Task ExportCurrentAsync()
    {
        if (Editor is null)
        {
            return;
        }

        if (Editor.IsDirty && !await SaveCurrentAsync())
        {
            return;
        }

        var path = _interactionService.SelectExportFile(CreateExportFileName(Editor.PresetName));

        if (path is null)
        {
            return;
        }

        try
        {
            await _repository.ExportAsync(Editor.Preset, path);
            StatusMessage = Get("PresetExportedStatus");
            _interactionService.ShowInformation(StatusMessage);
        }
        catch (Exception exception)
        {
            _interactionService.ShowError(string.Format(
                CultureInfo.CurrentCulture,
                Get("PresetExportFailedFormat"),
                exception.Message));
        }
    }

    internal async Task RecordCurrentAsync()
    {
        if (Editor is null ||
            _recordingWorkflowService is null ||
            _executionWorkflowService?.IsActive == true)
        {
            return;
        }

        await _recordingWorkflowService.RecordAsync(Editor, SaveCurrentAsync);
        OnPropertyChanged(nameof(IsEditorDirty));
    }

    internal async Task StartExecutionAsync()
    {
        if (Editor is null || IsExecutionActive)
        {
            return;
        }

        await ExecutePresetAsync(Editor.Preset, Editor.IsDirty);
    }

    public async Task HandleHotKeyAsync(HotKeyCommand command)
    {
        switch (command)
        {
            case HotKeyCommand.StartTask:
                if (Editor is null)
                {
                    _interactionService.ShowError(Get("HotKeyNoCurrentPreset"));
                    return;
                }

                await StartExecutionAsync();
                break;
            case HotKeyCommand.PauseTask:
                if (_executionWorkflowService is not null)
                {
                    RunExecutionControl(_executionWorkflowService.Pause);
                }
                break;
            case HotKeyCommand.ResumeTask:
                if (_executionWorkflowService is not null)
                {
                    RunExecutionControl(_executionWorkflowService.Resume);
                }
                break;
            case HotKeyCommand.StopTask:
                await StopExecutionAsync();
                break;
            case HotKeyCommand.StartRecording:
                if (Editor is null)
                {
                    _interactionService.ShowError(Get("HotKeyNoCurrentPreset"));
                    return;
                }

                await RecordCurrentAsync();
                break;
            case HotKeyCommand.StopRecording:
                _recordingWorkflowService?.RequestStop();
                break;
        }
    }

    private async Task RunPresetFromListAsync(PresetListItemViewModel item)
    {
        if (_executionWorkflowService is null || IsExecutionActive)
        {
            return;
        }

        try
        {
            var preset = await _repository.LoadAsync(item.Summary.Id);
            if (preset is null)
            {
                _interactionService.ShowError(Get("PresetLoadFailedMessage"));
                return;
            }

            await ExecutePresetAsync(preset, isUnsavedVersion: false);
        }
        catch (Exception exception)
        {
            _interactionService.ShowError(exception.Message);
        }
    }

    private async Task DeletePresetAsync(PresetListItemViewModel item)
    {
        if (!_interactionService.ConfirmDeletePreset(item.Name))
        {
            return;
        }

        try
        {
            await _repository.DeleteAsync(item.Summary.Id);
            Presets.Remove(item);
            StatusMessage = Get("PresetDeletedStatus");
        }
        catch (Exception exception)
        {
            _interactionService.ShowError(string.Format(
                CultureInfo.CurrentCulture,
                Get("PresetDeleteFailedFormat"),
                exception.Message));
        }
    }

    private async Task ExecutePresetAsync(AutomationPreset preset, bool isUnsavedVersion)
    {
        if (_executionWorkflowService is null || IsExecutionActive)
        {
            return;
        }

        var windowMatch = preset.TargetMode == TargetMode.GlobalScreen ||
            preset.WindowTarget is null || _windowCatalogService is null
            ? null
            : WindowTargetMatcher.Match(
                preset.WindowTarget,
                _windowCatalogService.GetVisibleWindows());
        var preflight = new ExecutionPreflightService().Check(
            preset,
            new ExecutionPreflightContext(
                _executionWorkflowService.GetAvailableMonitors(),
                IsUnsavedVersion: isUnsavedVersion,
                HasActiveExecution: IsExecutionActive,
                IsWindowTargetUnavailable: windowMatch?.Status == WindowTargetMatchStatus.NotFound,
                IsWindowTargetAmbiguous: windowMatch?.Status == WindowTargetMatchStatus.Ambiguous,
                HasHigherIntegrityTarget: windowMatch?.Window is { ProcessId: > 0 } window &&
                    new ProcessIntegrityService().IsHigherIntegrityProcess(window.ProcessId)));
        if (preflight.IsBlocked)
        {
            _interactionService.ShowError(string.Join(
                Environment.NewLine,
                preflight.Issues
                    .Where(issue => issue.Severity == PreflightSeverity.Blocking)
                    .Select(issue => issue.Message)));
            return;
        }

        var hasInfiniteRisk = preflight.Issues.Any(issue =>
            issue.Code == AutomationPresetValidator.InfiniteGroupBlocksFollowingCode);
        if (hasInfiniteRisk && !_interactionService.ConfirmInfiniteExecutionRisk())
        {
            return;
        }

        _executionNotice = isUnsavedVersion
            ? Get("ExecutionUnsavedVersionNotice")
            : string.Empty;
        OnPropertyChanged(nameof(ExecutionNotice));

        try
        {
            var result = await _executionWorkflowService.StartAsync(
                preset,
                confirmInfiniteGroupRisk: hasInfiniteRisk,
                isUnsavedVersion: isUnsavedVersion);
            if (!result.Succeeded && !result.WasStopped)
            {
                var message = string.Format(
                    CultureInfo.CurrentCulture,
                    Get("ExecutionFailedNoticeFormat"),
                    result.ErrorMessage);
                _interactionService.ShowError(message);
            }

            _executionNotice = result.Succeeded
                ? Get("ExecutionCompletedNotice")
                : result.WasStopped
                    ? Get("ExecutionStoppedNotice")
                    : string.Format(
                        CultureInfo.CurrentCulture,
                        Get("ExecutionFailedNoticeFormat"),
                        result.ErrorMessage);
        }
        catch (Exception exception)
        {
            _executionNotice = string.Format(
                CultureInfo.CurrentCulture,
                Get("ExecutionFailedNoticeFormat"),
                exception.Message);
            _interactionService.ShowError(_executionNotice);
        }
        finally
        {
            OnPropertyChanged(nameof(ExecutionNotice));
            RefreshExecutionProperties();
        }
    }

    private async Task StopExecutionAsync()
    {
        if (_executionWorkflowService is null)
        {
            return;
        }

        try
        {
            await _executionWorkflowService.StopAsync();
        }
        catch (Exception exception)
        {
            _interactionService.ShowError(exception.Message);
        }
    }

    private void RunExecutionControl(Action? action)
    {
        if (action is null)
        {
            return;
        }

        try
        {
            action();
        }
        catch (Exception exception)
        {
            _interactionService.ShowError(exception.Message);
        }
    }

    private void OnExecutionSnapshotChanged(object? sender, ExecutionSnapshot snapshot)
    {
        _executionSnapshot = snapshot;
        RefreshExecutionProperties();
    }

    private void RefreshExecutionProperties()
    {
        OnPropertyChanged(nameof(CanStartExecution));
        OnPropertyChanged(nameof(CanPauseExecution));
        OnPropertyChanged(nameof(CanResumeExecution));
        OnPropertyChanged(nameof(CanStepExecution));
        OnPropertyChanged(nameof(CanStopExecution));
        OnPropertyChanged(nameof(CanEditPreset));
        OnPropertyChanged(nameof(IsExecutionActive));
        OnPropertyChanged(nameof(ExecutionStateText));
        OnPropertyChanged(nameof(ExecutionProgressText));
        OnPropertyChanged(nameof(ExecutionActionText));
        OnPropertyChanged(nameof(ExecutionLoopText));
        OnPropertyChanged(nameof(ExecutionElapsedText));
        OnPropertyChanged(nameof(ExecutionNotice));
        OnPropertyChanged(nameof(TaskStatusText));
    }

    private ActionEditorViewModel CreateEditor(AutomationPreset preset)
    {
        return new ActionEditorViewModel(
            _localizationService,
            preset,
            _coordinatePickerService,
            _windowTargetPickerService,
            _displayMonitorService,
            _windowCatalogService,
            _coordinateVisualizationService);
    }

    private void OnEditorPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ActionEditorViewModel.IsDirty))
        {
            OnPropertyChanged(nameof(IsEditorDirty));
        }
    }

    private void OnCultureChanged()
    {
        LibraryHeading = Get("PresetLibraryHeading");
        LibraryDescription = Get("PresetLibraryDescription");
        NewPresetButtonText = Get("PresetNewButton");
        ImportPresetButtonText = Get("PresetImportButton");
        RunPresetToolTip = Get("PresetRunToolTip");
        DeletePresetToolTip = Get("PresetDeleteButton");
        SearchPlaceholder = Get("PresetSearchPlaceholder");
        EmptyLibraryText = Get("PresetLibraryEmpty");
        EmptyLibraryTitle = Get("PresetLibraryEmptyTitle");
        BackButtonText = Get("PresetBackButton");
        SaveButtonText = Get("PresetSaveButton");
        ExportButtonText = Get("PresetExportButton");
        PresetNameLabel = Get("PresetNameLabel");
        PresetDescriptionLabel = Get("PresetDescriptionLabel");
        UnsavedIndicatorText = Get("PresetUnsavedIndicator");
        RecordButtonText = Get("RecordingStartButton");
        StartExecutionButtonText = Get("ExecutionStartButton");
        PauseExecutionButtonText = Get("ExecutionPauseButton");
        ResumeExecutionButtonText = Get("ExecutionResumeButton");
        StepExecutionButtonText = Get("ExecutionStepButton");
        StopExecutionButtonText = Get("ExecutionStopButton");
        SortOptions =
        [
            new(PresetSortOption.NameAsc, Get("PresetSortNameAsc")),
            new(PresetSortOption.NameDesc, Get("PresetSortNameDesc")),
            new(PresetSortOption.CreatedDesc, Get("PresetSortCreatedDesc")),
            new(PresetSortOption.CreatedAsc, Get("PresetSortCreatedAsc")),
            new(PresetSortOption.UpdatedDesc, Get("PresetSortUpdatedDesc")),
            new(PresetSortOption.UpdatedAsc, Get("PresetSortUpdatedAsc"))
        ];

        OnPropertyChanged(nameof(LibraryHeading));
        OnPropertyChanged(nameof(LibraryDescription));
        OnPropertyChanged(nameof(NewPresetButtonText));
        OnPropertyChanged(nameof(ImportPresetButtonText));
        OnPropertyChanged(nameof(RunPresetToolTip));
        OnPropertyChanged(nameof(DeletePresetToolTip));
        OnPropertyChanged(nameof(SearchPlaceholder));
        OnPropertyChanged(nameof(EmptyLibraryText));
        OnPropertyChanged(nameof(EmptyLibraryTitle));
        OnPropertyChanged(nameof(BackButtonText));
        OnPropertyChanged(nameof(SaveButtonText));
        OnPropertyChanged(nameof(ExportButtonText));
        OnPropertyChanged(nameof(PresetNameLabel));
        OnPropertyChanged(nameof(PresetDescriptionLabel));
        OnPropertyChanged(nameof(UnsavedIndicatorText));
        OnPropertyChanged(nameof(RecordButtonText));
        OnPropertyChanged(nameof(StartExecutionButtonText));
        OnPropertyChanged(nameof(PauseExecutionButtonText));
        OnPropertyChanged(nameof(ResumeExecutionButtonText));
        OnPropertyChanged(nameof(StepExecutionButtonText));
        OnPropertyChanged(nameof(StopExecutionButtonText));
        OnPropertyChanged(nameof(SortOptions));
        OnPropertyChanged(nameof(ExecutionStateText));
        OnPropertyChanged(nameof(ExecutionProgressText));
        OnPropertyChanged(nameof(ExecutionActionText));
        OnPropertyChanged(nameof(ExecutionLoopText));
        OnPropertyChanged(nameof(TaskStatusText));
    }

    private void NotifyCatalogChanged()
    {
        OnPropertyChanged(nameof(HasPresets));
        OnPropertyChanged(nameof(HasCatalogIssues));
    }

    private static string CreateExportFileName(string presetName)
    {
        var invalidCharacters = Path.GetInvalidFileNameChars();
        var safeName = new string(presetName
            .Select(character => invalidCharacters.Contains(character) ? '_' : character)
            .ToArray());
        return $"{safeName}.autoflow";
    }

    private string Get(string resourceKey)
    {
        return _localizationService.GetString(resourceKey);
    }

    private void CaptureDisplayEnvironment(AutomationPreset preset)
    {
        if (_displayMonitorService is null || preset.DisplayEnvironment.Monitors.Count > 0)
        {
            return;
        }

        preset.DisplayEnvironment.Monitors = _displayMonitorService.GetMonitors()
            .Select(monitor => new RecordedDisplayMonitor
            {
                DeviceName = monitor.DeviceName,
                Left = monitor.Left,
                Top = monitor.Top,
                Width = monitor.Width,
                Height = monitor.Height,
                DpiX = monitor.DpiX,
                DpiY = monitor.DpiY
            })
            .ToList();
    }
}
