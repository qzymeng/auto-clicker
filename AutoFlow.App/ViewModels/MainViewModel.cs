using System.ComponentModel;
using AutoFlow.App.Logs;
using AutoFlow.App.Presets;
using AutoFlow.App.Scheduling;
using AutoFlow.App.Settings;
using AutoFlow.Core.Localization;

namespace AutoFlow.App.ViewModels;

public sealed class MainViewModel : ObservableObject
{
    private readonly ILocalizationService _localizationService;
    private NavigationItem _selectedNavigationItem;

    public MainViewModel(
        ILocalizationService localizationService,
        PresetWorkspaceViewModel? presetWorkspace = null,
        SchedulePageViewModel? scheduleWorkspace = null,
        SettingsPageViewModel? settingsWorkspace = null,
        LogBrowserViewModel? logWorkspace = null)
    {
        _localizationService = localizationService
            ?? throw new ArgumentNullException(nameof(localizationService));

        NavigationItems =
        [
            new(
                localizationService.GetString("HomeTitle"),
                localizationService.GetString("HomeDescription"),
                "\uE80F"),
            new(
                localizationService.GetString("PresetsTitle"),
                localizationService.GetString("PresetsDescription"),
                "\uE8F1"),
            new(
                localizationService.GetString("SchedulesTitle"),
                localizationService.GetString("SchedulesDescription"),
                "\uE823"),
            new(
                localizationService.GetString("LogsTitle"),
                localizationService.GetString("LogsDescription"),
                "\uE7C4"),
            new(
                localizationService.GetString("SettingsTitle"),
                localizationService.GetString("SettingsDescription"),
                "\uE713")
        ];

        _selectedNavigationItem = NavigationItems[0];
        PresetWorkspace = presetWorkspace;
        ScheduleWorkspace = scheduleWorkspace;
        SettingsWorkspace = settingsWorkspace;
        LogWorkspace = logWorkspace;

        if (PresetWorkspace is not null)
        {
            PresetWorkspace.PropertyChanged += OnPresetWorkspacePropertyChanged;
        }

        AppSubtitle = localizationService.GetString("AppSubtitle");
        FoundationReadyTitle = localizationService.GetString("FoundationReadyTitle");
        FoundationReadyDescription = localizationService.GetString("FoundationReadyDescription");
        DevelopmentStatus = localizationService.GetString("DevelopmentStatus");
        NewPresetButton = localizationService.GetString("NewPresetButton");
        ImportPresetButton = localizationService.GetString("ImportPresetButton");
        PendingFeatureTooltip = localizationService.GetString("PendingFeatureTooltip");
        _idleTaskStatus = localizationService.GetString("TaskStatusIdle");

        localizationService.CultureChanged += OnCultureChanged;
    }

    public IReadOnlyList<NavigationItem> NavigationItems { get; }

    public PresetWorkspaceViewModel? PresetWorkspace { get; }

    public SchedulePageViewModel? ScheduleWorkspace { get; }

    public SettingsPageViewModel? SettingsWorkspace { get; }

    public LogBrowserViewModel? LogWorkspace { get; }

    public NavigationItem SelectedNavigationItem
    {
        get => _selectedNavigationItem;
        set
        {
            ArgumentNullException.ThrowIfNull(value);

            if (!SetProperty(ref _selectedNavigationItem, value))
            {
                return;
            }

            OnPropertyChanged(nameof(CurrentTitle));
            OnPropertyChanged(nameof(CurrentDescription));
            NotifyPageVisibilityChanged();
        }
    }

    public bool IsOverviewVisible =>
        !IsPresetLibraryVisible && !IsPresetEditorVisible && !IsScheduleVisible &&
        !IsLogBrowserVisible && !IsSettingsVisible;

    public bool IsPresetLibraryVisible =>
        PresetWorkspace is not null &&
        ReferenceEquals(SelectedNavigationItem, NavigationItems[1]) &&
        !PresetWorkspace.IsEditing;

    public bool IsPresetEditorVisible =>
        PresetWorkspace is not null &&
        ReferenceEquals(SelectedNavigationItem, NavigationItems[1]) &&
        PresetWorkspace.IsEditing;

    public bool IsScheduleVisible =>
        ScheduleWorkspace is not null &&
        ReferenceEquals(SelectedNavigationItem, NavigationItems[2]);

    public bool IsLogBrowserVisible =>
        LogWorkspace is not null &&
        ReferenceEquals(SelectedNavigationItem, NavigationItems[3]);

    public bool IsSettingsVisible =>
        SettingsWorkspace is not null &&
        ReferenceEquals(SelectedNavigationItem, NavigationItems[4]);

    public string AppSubtitle { get; private set; }

    public string CurrentTitle => SelectedNavigationItem.Title;

    public string CurrentDescription => SelectedNavigationItem.Description;

    public string FoundationReadyTitle { get; private set; }

    public string FoundationReadyDescription { get; private set; }

    public string DevelopmentStatus { get; private set; }

    public string NewPresetButton { get; private set; }

    public string ImportPresetButton { get; private set; }

    public string PendingFeatureTooltip { get; private set; }

    private string _idleTaskStatus;

    public string TaskStatus => PresetWorkspace?.TaskStatusText ?? _idleTaskStatus;

    public async Task<bool> NavigateAsync(NavigationItem navigationItem)
    {
        ArgumentNullException.ThrowIfNull(navigationItem);

        if (!NavigationItems.Contains(navigationItem))
        {
            throw new ArgumentException("导航项不属于当前主窗口。", nameof(navigationItem));
        }

        if (PresetWorkspace?.IsEditing == true &&
            (!ReferenceEquals(navigationItem, NavigationItems[1]) ||
             ReferenceEquals(navigationItem, SelectedNavigationItem)))
        {
            if (!await PresetWorkspace.TryLeaveEditorAsync())
            {
                return false;
            }
        }

        SelectedNavigationItem = navigationItem;

        if (PresetWorkspace is not null &&
            ReferenceEquals(navigationItem, NavigationItems[1]))
        {
            await PresetWorkspace.RefreshAsync();
        }

        if (ScheduleWorkspace is not null &&
            ReferenceEquals(navigationItem, NavigationItems[2]))
        {
            await ScheduleWorkspace.RefreshAsync();
        }

        if (LogWorkspace is not null &&
            ReferenceEquals(navigationItem, NavigationItems[3]))
        {
            await LogWorkspace.RefreshAsync();
        }

        return true;
    }

    private void OnCultureChanged()
    {
        var loc = _localizationService;
        NavigationItems[0].Title = loc.GetString("HomeTitle");
        NavigationItems[0].Description = loc.GetString("HomeDescription");
        NavigationItems[1].Title = loc.GetString("PresetsTitle");
        NavigationItems[1].Description = loc.GetString("PresetsDescription");
        NavigationItems[2].Title = loc.GetString("SchedulesTitle");
        NavigationItems[2].Description = loc.GetString("SchedulesDescription");
        NavigationItems[3].Title = loc.GetString("LogsTitle");
        NavigationItems[3].Description = loc.GetString("LogsDescription");
        NavigationItems[4].Title = loc.GetString("SettingsTitle");
        NavigationItems[4].Description = loc.GetString("SettingsDescription");

        AppSubtitle = loc.GetString("AppSubtitle");
        FoundationReadyTitle = loc.GetString("FoundationReadyTitle");
        FoundationReadyDescription = loc.GetString("FoundationReadyDescription");
        DevelopmentStatus = loc.GetString("DevelopmentStatus");
        NewPresetButton = loc.GetString("NewPresetButton");
        ImportPresetButton = loc.GetString("ImportPresetButton");
        PendingFeatureTooltip = loc.GetString("PendingFeatureTooltip");
        _idleTaskStatus = loc.GetString("TaskStatusIdle");

        OnPropertyChanged(nameof(AppSubtitle));
        OnPropertyChanged(nameof(FoundationReadyTitle));
        OnPropertyChanged(nameof(FoundationReadyDescription));
        OnPropertyChanged(nameof(DevelopmentStatus));
        OnPropertyChanged(nameof(NewPresetButton));
        OnPropertyChanged(nameof(ImportPresetButton));
        OnPropertyChanged(nameof(PendingFeatureTooltip));
        OnPropertyChanged(nameof(TaskStatus));
        OnPropertyChanged(nameof(CurrentTitle));
        OnPropertyChanged(nameof(CurrentDescription));
    }

    private void OnPresetWorkspacePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(PresetWorkspaceViewModel.IsEditing))
        {
            NotifyPageVisibilityChanged();
        }

        if (e.PropertyName == nameof(PresetWorkspaceViewModel.TaskStatusText))
        {
            OnPropertyChanged(nameof(TaskStatus));
        }
    }

    private void NotifyPageVisibilityChanged()
    {
        OnPropertyChanged(nameof(IsOverviewVisible));
        OnPropertyChanged(nameof(IsPresetLibraryVisible));
        OnPropertyChanged(nameof(IsPresetEditorVisible));
        OnPropertyChanged(nameof(IsScheduleVisible));
        OnPropertyChanged(nameof(IsLogBrowserVisible));
        OnPropertyChanged(nameof(IsSettingsVisible));
    }
}
