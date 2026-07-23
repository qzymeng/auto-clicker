using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Input;
using AutoFlow.App.Editor;
using AutoFlow.App.Presets;
using AutoFlow.App.ViewModels;
using AutoFlow.Core.Automation.Presets;
using AutoFlow.Core.Localization;
using AutoFlow.Core.Scheduling;

namespace AutoFlow.App.Scheduling;

public sealed class SchedulePageViewModel : ObservableObject
{
    private readonly IScheduleRepository _repository;
    private readonly IPresetRepository _presetRepository;
    private readonly ILocalizationService _localizationService;
    private readonly Action _refreshNavigation;
    private ScheduleListItemViewModel? _selectedItem;

    public SchedulePageViewModel(
        IScheduleRepository repository,
        IPresetRepository presetRepository,
        ILocalizationService localizationService,
        Action refreshNavigation)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _presetRepository = presetRepository
            ?? throw new ArgumentNullException(nameof(presetRepository));
        _localizationService = localizationService
            ?? throw new ArgumentNullException(nameof(localizationService));
        _refreshNavigation = refreshNavigation
            ?? throw new ArgumentNullException(nameof(refreshNavigation));

        Heading = localizationService.GetString("SchedulePageHeading");
        Description = localizationService.GetString("SchedulePageDescription");
        NewButtonText = localizationService.GetString("ScheduleNewButton");
        EmptyTitle = localizationService.GetString("ScheduleEmptyTitle");
        EmptyText = localizationService.GetString("ScheduleEmptyText");

        NewCommand = new AsyncRelayCommand(CreateNewAsync);
        EditCommand = new AsyncRelayCommand<ScheduleListItemViewModel>(EditAsync);
        DeleteCommand = new AsyncRelayCommand<ScheduleListItemViewModel>(DeleteAsync);
        ToggleEnabledCommand = new AsyncRelayCommand<ScheduleListItemViewModel>(ToggleEnabledAsync);
        localizationService.CultureChanged += OnCultureChanged;

        _ = RefreshAsync();
    }

    public string Heading { get; private set; }
    public string Description { get; private set; }
    public string NewButtonText { get; private set; }
    public string EmptyTitle { get; private set; }
    public string EmptyText { get; private set; }

    public ObservableCollection<ScheduleListItemViewModel> Items { get; } = [];

    public bool HasItems => Items.Count > 0;

    public ICommand NewCommand { get; }
    public ICommand EditCommand { get; }
    public ICommand DeleteCommand { get; }
    public ICommand ToggleEnabledCommand { get; }

    public ScheduleListItemViewModel? SelectedItem
    {
        get => _selectedItem;
        set => SetProperty(ref _selectedItem, value);
    }

    public async Task RefreshAsync()
    {
        var schedules = await _repository.ListAsync();
        Items.Clear();
        foreach (var schedule in schedules.OrderByDescending(s => s.CreatedAtUtc))
        {
            Items.Add(new ScheduleListItemViewModel(schedule, _localizationService));
        }

        OnPropertyChanged(nameof(HasItems));
    }

    private async Task CreateNewAsync()
    {
        var catalog = await _presetRepository.ListAsync();
        if (catalog.Presets.Count == 0)
        {
            return;
        }

        var dialog = new ScheduleEditDialog(catalog.Presets, _localizationService);
        dialog.Owner = System.Windows.Application.Current.MainWindow;
        if (dialog.ShowDialog() != true || dialog.Result is null)
        {
            return;
        }

        await _repository.SaveAsync(dialog.Result);
        await RefreshAsync();
    }

    private async Task EditAsync(ScheduleListItemViewModel? item)
    {
        if (item is null)
        {
            return;
        }

        var catalog = await _presetRepository.ListAsync();
        var dialog = new ScheduleEditDialog(catalog.Presets, _localizationService, item.Schedule);
        dialog.Owner = System.Windows.Application.Current.MainWindow;
        if (dialog.ShowDialog() != true || dialog.Result is null)
        {
            return;
        }

        await _repository.SaveAsync(dialog.Result);
        await RefreshAsync();
    }

    private async Task DeleteAsync(ScheduleListItemViewModel? item)
    {
        if (item is null)
        {
            return;
        }

        var result = System.Windows.MessageBox.Show(
            System.Windows.Application.Current.MainWindow,
            string.Format(
                CultureInfo.CurrentCulture,
                _localizationService.GetString("ScheduleDeleteConfirmMessageFormat"),
                item.Schedule.PresetName),
            _localizationService.GetString("ScheduleDeleteConfirmTitle"),
            System.Windows.MessageBoxButton.YesNo,
            System.Windows.MessageBoxImage.Warning);

        if (result != System.Windows.MessageBoxResult.Yes)
        {
            return;
        }

        await _repository.DeleteAsync(item.Schedule.Id);
        await RefreshAsync();
    }

    private void OnCultureChanged()
    {
        var loc = _localizationService;
        Heading = loc.GetString("SchedulePageHeading");
        Description = loc.GetString("SchedulePageDescription");
        NewButtonText = loc.GetString("ScheduleNewButton");
        EmptyTitle = loc.GetString("ScheduleEmptyTitle");
        EmptyText = loc.GetString("ScheduleEmptyText");

        OnPropertyChanged(nameof(Heading));
        OnPropertyChanged(nameof(Description));
        OnPropertyChanged(nameof(NewButtonText));
        OnPropertyChanged(nameof(EmptyTitle));
        OnPropertyChanged(nameof(EmptyText));
    }

    private async Task ToggleEnabledAsync(ScheduleListItemViewModel? item)
    {
        if (item is null)
        {
            return;
        }

        item.Schedule.IsEnabled = !item.Schedule.IsEnabled;
        item.Schedule.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await _repository.SaveAsync(item.Schedule);
        await RefreshAsync();
    }
}
