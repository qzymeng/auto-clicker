using System.ComponentModel;
using AutoFlow.App.Presets;
using AutoFlow.App.Scheduling;
using AutoFlow.App.Settings;
using AutoFlow.Core.Localization;

namespace AutoFlow.App.ViewModels;

public sealed class MainViewModel : ObservableObject
{
    private NavigationItem _selectedNavigationItem;

    public MainViewModel(
        ILocalizationService localizationService,
        PresetWorkspaceViewModel? presetWorkspace = null,
        SchedulePageViewModel? scheduleWorkspace = null,
        SettingsPageViewModel? settingsWorkspace = null)
    {
        ArgumentNullException.ThrowIfNull(localizationService);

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
                localizationService.GetString("SettingsTitle"),
                localizationService.GetString("SettingsDescription"),
                "\uE713")
        ];

        _selectedNavigationItem = NavigationItems[0];
        PresetWorkspace = presetWorkspace;
        ScheduleWorkspace = scheduleWorkspace;
        SettingsWorkspace = settingsWorkspace;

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
    }

    public IReadOnlyList<NavigationItem> NavigationItems { get; }

    public PresetWorkspaceViewModel? PresetWorkspace { get; }

    public SchedulePageViewModel? ScheduleWorkspace { get; }

    public SettingsPageViewModel? SettingsWorkspace { get; }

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
        !IsPresetLibraryVisible && !IsPresetEditorVisible && !IsScheduleVisible && !IsSettingsVisible;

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

    public bool IsSettingsVisible =>
        SettingsWorkspace is not null &&
        ReferenceEquals(SelectedNavigationItem, NavigationItems[3]);

    public string AppSubtitle { get; }

    public string CurrentTitle => SelectedNavigationItem.Title;

    public string CurrentDescription => SelectedNavigationItem.Description;

    public string FoundationReadyTitle { get; }

    public string FoundationReadyDescription { get; }

    public string DevelopmentStatus { get; }

    public string NewPresetButton { get; }

    public string ImportPresetButton { get; }

    public string PendingFeatureTooltip { get; }

    private readonly string _idleTaskStatus;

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

        return true;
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
        OnPropertyChanged(nameof(IsSettingsVisible));
    }
}
