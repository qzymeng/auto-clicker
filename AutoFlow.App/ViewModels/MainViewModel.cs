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
        LogBrowserViewModel? logWorkspace = null,
        bool isAdmin = false)
    {
        _localizationService = localizationService
            ?? throw new ArgumentNullException(nameof(localizationService));

        NavigationItems =
        [
            new(
                localizationService.GetString("PresetsTitle"),
                localizationService.GetString("PresetsDescription"),
                "Icon.Navigation.Presets"),
            new(
                localizationService.GetString("SchedulesTitle"),
                localizationService.GetString("SchedulesDescription"),
                "Icon.Navigation.Schedules"),
            new(
                localizationService.GetString("LogsTitle"),
                localizationService.GetString("LogsDescription"),
                "Icon.Navigation.Logs"),
            new(
                localizationService.GetString("SettingsTitle"),
                localizationService.GetString("SettingsDescription"),
                "Icon.Navigation.Settings")
        ];

        _selectedNavigationItem = NavigationItems[0];
        PresetWorkspace = presetWorkspace;
        ScheduleWorkspace = scheduleWorkspace;
        SettingsWorkspace = settingsWorkspace;
        LogWorkspace = logWorkspace;
        IsRunningAsAdmin = isAdmin;

        if (PresetWorkspace is not null)
        {
            PresetWorkspace.PropertyChanged += OnPresetWorkspacePropertyChanged;
        }

        AppSubtitle = localizationService.GetString("AppSubtitle");
        _idleTaskStatus = localizationService.GetString("TaskStatusIdle");
        AdminStatusLabel = isAdmin
            ? localizationService.GetString("HomeAdminStatusYes")
            : localizationService.GetString("HomeAdminStatusNo");

        localizationService.CultureChanged += OnCultureChanged;
    }

    public IReadOnlyList<NavigationItem> NavigationItems { get; }

    public PresetWorkspaceViewModel? PresetWorkspace { get; }

    public SchedulePageViewModel? ScheduleWorkspace { get; }

    public SettingsPageViewModel? SettingsWorkspace { get; }

    public LogBrowserViewModel? LogWorkspace { get; }

    public bool IsRunningAsAdmin { get; }

    public string AdminStatusLabel { get; private set; }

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

    public bool IsPresetLibraryVisible =>
        PresetWorkspace is not null &&
        ReferenceEquals(SelectedNavigationItem, NavigationItems[0]) &&
        !PresetWorkspace.IsEditing;

    public bool IsPresetEditorVisible =>
        PresetWorkspace is not null &&
        ReferenceEquals(SelectedNavigationItem, NavigationItems[0]) &&
        PresetWorkspace.IsEditing;

    public bool IsScheduleVisible =>
        ScheduleWorkspace is not null &&
        ReferenceEquals(SelectedNavigationItem, NavigationItems[1]);

    public bool IsLogBrowserVisible =>
        LogWorkspace is not null &&
        ReferenceEquals(SelectedNavigationItem, NavigationItems[2]);

    public bool IsSettingsVisible =>
        SettingsWorkspace is not null &&
        ReferenceEquals(SelectedNavigationItem, NavigationItems[3]);

    public string AppSubtitle { get; private set; }

    public string CurrentTitle => SelectedNavigationItem.Title;

    public string CurrentDescription => SelectedNavigationItem.Description;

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
            (!ReferenceEquals(navigationItem, NavigationItems[0]) ||
             ReferenceEquals(navigationItem, SelectedNavigationItem)))
        {
            if (!await PresetWorkspace.TryLeaveEditorAsync())
            {
                return false;
            }
        }

        SelectedNavigationItem = navigationItem;

        if (PresetWorkspace is not null &&
            ReferenceEquals(navigationItem, NavigationItems[0]))
        {
            await PresetWorkspace.RefreshAsync();
        }

        if (ScheduleWorkspace is not null &&
            ReferenceEquals(navigationItem, NavigationItems[1]))
        {
            await ScheduleWorkspace.RefreshAsync();
        }

        if (LogWorkspace is not null &&
            ReferenceEquals(navigationItem, NavigationItems[2]))
        {
            await LogWorkspace.RefreshAsync();
        }

        return true;
    }

    private void OnCultureChanged()
    {
        var loc = _localizationService;
        NavigationItems[0].Title = loc.GetString("PresetsTitle");
        NavigationItems[0].Description = loc.GetString("PresetsDescription");
        NavigationItems[1].Title = loc.GetString("SchedulesTitle");
        NavigationItems[1].Description = loc.GetString("SchedulesDescription");
        NavigationItems[2].Title = loc.GetString("LogsTitle");
        NavigationItems[2].Description = loc.GetString("LogsDescription");
        NavigationItems[3].Title = loc.GetString("SettingsTitle");
        NavigationItems[3].Description = loc.GetString("SettingsDescription");

        AppSubtitle = loc.GetString("AppSubtitle");
        _idleTaskStatus = loc.GetString("TaskStatusIdle");
        AdminStatusLabel = IsRunningAsAdmin
            ? loc.GetString("HomeAdminStatusYes")
            : loc.GetString("HomeAdminStatusNo");

        OnPropertyChanged(nameof(AppSubtitle));
        OnPropertyChanged(nameof(TaskStatus));
        OnPropertyChanged(nameof(CurrentTitle));
        OnPropertyChanged(nameof(CurrentDescription));
        OnPropertyChanged(nameof(AdminStatusLabel));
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
        OnPropertyChanged(nameof(IsPresetLibraryVisible));
        OnPropertyChanged(nameof(IsPresetEditorVisible));
        OnPropertyChanged(nameof(IsScheduleVisible));
        OnPropertyChanged(nameof(IsLogBrowserVisible));
        OnPropertyChanged(nameof(IsSettingsVisible));
    }
}
