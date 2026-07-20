using System.ComponentModel;
using System.Globalization;
using System.Windows;
using AutoFlow.Core.Automation.Presets;
using AutoFlow.Core.Localization;
using AutoFlow.Core.Scheduling;

namespace AutoFlow.App.Scheduling;

public partial class ScheduleEditDialog : Window
{
    private readonly ViewModel _viewModel;

    public ScheduleEditDialog(
        IReadOnlyList<PresetSummary> presets,
        ILocalizationService localizationService,
        ScheduleConfiguration? existing = null)
    {
        InitializeComponent();
        _viewModel = new ViewModel(presets, localizationService, existing);
        DataContext = _viewModel;
        Title = _viewModel.Title;
    }

    public ScheduleConfiguration? Result { get; private set; }

    private void OnCancel(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }

    private void OnConfirm(object sender, RoutedEventArgs e)
    {
        if (_viewModel.TryBuild(out var result))
        {
            Result = result;
            DialogResult = true;
        }
        else
        {
            MessageBox.Show(_viewModel.ValidationError, "参数错误", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private sealed class ViewModel : INotifyPropertyChanged
    {
        private readonly ILocalizationService _localization;
        private readonly ScheduleConfiguration? _existing;
        private PresetSummary? _selectedPreset;
        private ScheduleKind _selectedKind = ScheduleKind.Daily;
        private string _hourText = "09";
        private string _minuteText = "00";
        private string _intervalMinutesText = "30";
        private string _targetDateText = DateTime.Now.ToString("yyyy-MM-dd");
        private string _targetHourText = "09";
        private string _targetMinuteText = "00";
        private bool _dayMon, _dayTue, _dayWed, _dayThu, _dayFri, _daySat, _daySun;

        public ViewModel(
            IReadOnlyList<PresetSummary> presets,
            ILocalizationService localization,
            ScheduleConfiguration? existing)
        {
            _localization = localization;
            _existing = existing;
            Presets = presets;
            IsNew = existing is null;

            if (existing is not null)
            {
                Title = localization.GetString("ScheduleEditTitle");
                _selectedPreset = presets.FirstOrDefault(p => p.Id == existing.PresetId);
                _selectedKind = existing.Kind;
                _hourText = existing.Time.Hour.ToString(CultureInfo.InvariantCulture);
                _minuteText = existing.Time.Minute.ToString(CultureInfo.InvariantCulture);
                _intervalMinutesText = existing.IntervalMinutes.ToString(CultureInfo.InvariantCulture);
                _dayMon = existing.Days.Contains(DayOfWeek.Monday);
                _dayTue = existing.Days.Contains(DayOfWeek.Tuesday);
                _dayWed = existing.Days.Contains(DayOfWeek.Wednesday);
                _dayThu = existing.Days.Contains(DayOfWeek.Thursday);
                _dayFri = existing.Days.Contains(DayOfWeek.Friday);
                _daySat = existing.Days.Contains(DayOfWeek.Saturday);
                _daySun = existing.Days.Contains(DayOfWeek.Sunday);
                if (existing.TargetAtUtc is { } targetAt)
                {
                    var local = targetAt.ToLocalTime();
                    _targetDateText = local.ToString("yyyy-MM-dd");
                    _targetHourText = local.Hour.ToString(CultureInfo.InvariantCulture);
                    _targetMinuteText = local.Minute.ToString(CultureInfo.InvariantCulture);
                }
            }
            else
            {
                Title = localization.GetString("ScheduleNewTitle");
                _selectedPreset = presets.FirstOrDefault();
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        public string Title { get; }
        public bool IsNew { get; }
        public IReadOnlyList<PresetSummary> Presets { get; }
        public ScheduleConfiguration? Result { get; private set; }
        public string? ValidationError { get; private set; }

        public PresetSummary? SelectedPreset
        {
            get => _selectedPreset;
            set { _selectedPreset = value; OnPropertyChanged(nameof(SelectedPreset)); }
        }

        public ScheduleKind SelectedKind
        {
            get => _selectedKind;
            set
            {
                _selectedKind = value;
                OnPropertyChanged(nameof(SelectedKind));
                OnPropertyChanged(nameof(ShowTime));
                OnPropertyChanged(nameof(ShowDays));
                OnPropertyChanged(nameof(ShowInterval));
                OnPropertyChanged(nameof(ShowTargetAt));
            }
        }

        public string HourText { get => _hourText; set { _hourText = value; OnPropertyChanged(nameof(HourText)); } }
        public string MinuteText { get => _minuteText; set { _minuteText = value; OnPropertyChanged(nameof(MinuteText)); } }
        public string IntervalMinutesText { get => _intervalMinutesText; set { _intervalMinutesText = value; OnPropertyChanged(nameof(IntervalMinutesText)); } }
        public string TargetDateText { get => _targetDateText; set { _targetDateText = value; OnPropertyChanged(nameof(TargetDateText)); } }
        public string TargetHourText { get => _targetHourText; set { _targetHourText = value; OnPropertyChanged(nameof(TargetHourText)); } }
        public string TargetMinuteText { get => _targetMinuteText; set { _targetMinuteText = value; OnPropertyChanged(nameof(TargetMinuteText)); } }

        public bool DayMon { get => _dayMon; set { _dayMon = value; OnPropertyChanged(nameof(DayMon)); } }
        public bool DayTue { get => _dayTue; set { _dayTue = value; OnPropertyChanged(nameof(DayTue)); } }
        public bool DayWed { get => _dayWed; set { _dayWed = value; OnPropertyChanged(nameof(DayWed)); } }
        public bool DayThu { get => _dayThu; set { _dayThu = value; OnPropertyChanged(nameof(DayThu)); } }
        public bool DayFri { get => _dayFri; set { _dayFri = value; OnPropertyChanged(nameof(DayFri)); } }
        public bool DaySat { get => _daySat; set { _daySat = value; OnPropertyChanged(nameof(DaySat)); } }
        public bool DaySun { get => _daySun; set { _daySun = value; OnPropertyChanged(nameof(DaySun)); } }

        public bool ShowTime => _selectedKind is ScheduleKind.Daily or ScheduleKind.Weekly;
        public bool ShowDays => _selectedKind == ScheduleKind.Weekly;
        public bool ShowInterval => _selectedKind == ScheduleKind.Interval;
        public bool ShowTargetAt => _selectedKind == ScheduleKind.Once;

        public bool TryBuild(out ScheduleConfiguration? result)
        {
            result = null;

            if (_selectedPreset is null)
            {
                ValidationError = "请选择预设。";
                return false;
            }

            var schedule = _existing ?? new ScheduleConfiguration();
            schedule.PresetId = _selectedPreset.Id;
            schedule.PresetName = _selectedPreset.Name;
            schedule.Kind = _selectedKind;
            schedule.UpdatedAtUtc = DateTimeOffset.UtcNow;

            if (ShowTime)
            {
                if (!int.TryParse(_hourText, out var hour) || hour < 0 || hour > 23 ||
                    !int.TryParse(_minuteText, out var minute) || minute < 0 || minute > 59)
                {
                    ValidationError = "时间格式无效，请输入 HH:mm。";
                    return false;
                }

                schedule.Time = new TimeOnly(hour, minute);
            }

            if (ShowDays)
            {
                var days = new List<DayOfWeek>();
                if (_dayMon) days.Add(DayOfWeek.Monday);
                if (_dayTue) days.Add(DayOfWeek.Tuesday);
                if (_dayWed) days.Add(DayOfWeek.Wednesday);
                if (_dayThu) days.Add(DayOfWeek.Thursday);
                if (_dayFri) days.Add(DayOfWeek.Friday);
                if (_daySat) days.Add(DayOfWeek.Saturday);
                if (_daySun) days.Add(DayOfWeek.Sunday);

                if (days.Count == 0)
                {
                    ValidationError = "请至少选择一个星期几。";
                    return false;
                }

                schedule.Days = days.ToArray();
            }

            if (ShowInterval)
            {
                if (!int.TryParse(_intervalMinutesText, out var interval) || interval < 1)
                {
                    ValidationError = "间隔必须为正整数（分钟）。";
                    return false;
                }

                schedule.IntervalMinutes = interval;
            }

            if (ShowTargetAt)
            {
                if (!DateOnly.TryParse(_targetDateText, CultureInfo.CurrentCulture, out var date))
                {
                    ValidationError = "日期格式无效，请输入 yyyy-MM-dd。";
                    return false;
                }

                if (!int.TryParse(_targetHourText, out var hour) || hour < 0 || hour > 23 ||
                    !int.TryParse(_targetMinuteText, out var minute) || minute < 0 || minute > 59)
                {
                    ValidationError = "时间格式无效。";
                    return false;
                }

                var localDateTime = date.ToDateTime(new TimeOnly(hour, minute));
                schedule.TargetAtUtc = new DateTimeOffset(localDateTime, TimeZoneInfo.Local.GetUtcOffset(localDateTime));
            }

            result = schedule;
            return true;
        }

        private void OnPropertyChanged(string name)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }
}
