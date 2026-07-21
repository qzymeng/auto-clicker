using System.Windows.Input;
using AutoFlow.App.Editor;
using AutoFlow.App.ViewModels;
using AutoFlow.Core.Configuration;
using AutoFlow.Core.Localization;
using AutoFlow.Core.Scheduling;

namespace AutoFlow.App.Settings;

public sealed class SettingsPageViewModel : ObservableObject
{
    private readonly AppConfiguration _configuration;
    private readonly IConfigurationService _configurationService;
    private readonly IBootStartupService _startupService;
    private bool _registeredAtLoad;
    private CloseBehavior _selectedCloseBehavior;
    private int _countdownSeconds;
    private RecordingMode _selectedRecordingMode;
    private RecordingPrecision _selectedRecordingPrecision;
    private int _retentionDays;
    private int _maximumFailureScreenshotsPerPreset;
    private bool _isStartupEnabled;
    private string _errorMessage = string.Empty;
    private string _statusMessage = string.Empty;

    public SettingsPageViewModel(
        AppConfiguration configuration,
        IConfigurationService configurationService,
        IBootStartupService startupService,
        ILocalizationService localizationService)
    {
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        _configurationService = configurationService
            ?? throw new ArgumentNullException(nameof(configurationService));
        _startupService = startupService ?? throw new ArgumentNullException(nameof(startupService));
        ArgumentNullException.ThrowIfNull(localizationService);

        Heading = localizationService.GetString("SettingsPageHeading");
        Description = localizationService.GetString("SettingsPageDescription");
        GeneralSectionTitle = localizationService.GetString("SettingsGeneralSectionTitle");
        RecordingSectionTitle = localizationService.GetString("SettingsRecordingSectionTitle");
        LogsSectionTitle = localizationService.GetString("SettingsLogsSectionTitle");
        StartupSectionTitle = localizationService.GetString("SettingsStartupSectionTitle");
        CloseBehaviorLabel = localizationService.GetString("SettingsCloseBehaviorLabel");
        CountdownLabel = localizationService.GetString("SettingsCountdownLabel");
        RecordingModeLabel = localizationService.GetString("SettingsRecordingModeLabel");
        RecordingPrecisionLabel = localizationService.GetString("SettingsRecordingPrecisionLabel");
        RetentionDaysLabel = localizationService.GetString("SettingsRetentionDaysLabel");
        MaximumScreenshotsLabel = localizationService.GetString("SettingsMaximumScreenshotsLabel");
        StartupLabel = localizationService.GetString("SettingsStartupLabel");
        StartupDescription = localizationService.GetString("SettingsStartupDescription");
        SaveButtonText = localizationService.GetString("SettingsSaveButton");
        SavedMessage = localizationService.GetString("SettingsSavedMessage");
        InvalidRangeMessage = localizationService.GetString("SettingsInvalidRangeMessage");

        CloseBehaviorOptions =
        [
            new(CloseBehavior.Exit, localizationService.GetString("SettingsCloseExit")),
            new(CloseBehavior.MinimizeToTray, localizationService.GetString("SettingsCloseToTray"))
        ];
        RecordingModeOptions =
        [
            new(RecordingMode.KeyPositions, localizationService.GetString("RecordingModeKeyPositions")),
            new(RecordingMode.FullTrajectory, localizationService.GetString("RecordingModeFullTrajectory"))
        ];
        RecordingPrecisionOptions =
        [
            new(RecordingPrecision.High, localizationService.GetString("SettingsPrecisionHigh")),
            new(RecordingPrecision.Standard, localizationService.GetString("SettingsPrecisionStandard")),
            new(RecordingPrecision.Low, localizationService.GetString("SettingsPrecisionLow"))
        ];

        _selectedCloseBehavior = configuration.CloseBehavior;
        _countdownSeconds = configuration.Recording.CountdownSeconds;
        _selectedRecordingMode = configuration.Recording.DefaultMode;
        _selectedRecordingPrecision = configuration.Recording.DefaultPrecision;
        _retentionDays = configuration.Logs.RetentionDays;
        _maximumFailureScreenshotsPerPreset =
            configuration.Logs.MaximumFailureScreenshotsPerPreset;

        try
        {
            _registeredAtLoad = startupService.IsRegistered();
            _isStartupEnabled = _registeredAtLoad;
        }
        catch (Exception exception)
        {
            SetError(exception.Message);
        }

        SaveCommand = new AsyncRelayCommand(async () => await SaveAsync());
    }

    public string Heading { get; }
    public string Description { get; }
    public string GeneralSectionTitle { get; }
    public string RecordingSectionTitle { get; }
    public string LogsSectionTitle { get; }
    public string StartupSectionTitle { get; }
    public string CloseBehaviorLabel { get; }
    public string CountdownLabel { get; }
    public string RecordingModeLabel { get; }
    public string RecordingPrecisionLabel { get; }
    public string RetentionDaysLabel { get; }
    public string MaximumScreenshotsLabel { get; }
    public string StartupLabel { get; }
    public string StartupDescription { get; }
    public string SaveButtonText { get; }
    public string SavedMessage { get; }
    public string InvalidRangeMessage { get; }
    public IReadOnlyList<SettingOption<CloseBehavior>> CloseBehaviorOptions { get; }
    public IReadOnlyList<SettingOption<RecordingMode>> RecordingModeOptions { get; }
    public IReadOnlyList<SettingOption<RecordingPrecision>> RecordingPrecisionOptions { get; }
    public ICommand SaveCommand { get; }

    public CloseBehavior SelectedCloseBehavior
    {
        get => _selectedCloseBehavior;
        set => SetProperty(ref _selectedCloseBehavior, value);
    }

    public int CountdownSeconds
    {
        get => _countdownSeconds;
        set => SetProperty(ref _countdownSeconds, value);
    }

    public RecordingMode SelectedRecordingMode
    {
        get => _selectedRecordingMode;
        set => SetProperty(ref _selectedRecordingMode, value);
    }

    public RecordingPrecision SelectedRecordingPrecision
    {
        get => _selectedRecordingPrecision;
        set => SetProperty(ref _selectedRecordingPrecision, value);
    }

    public int RetentionDays
    {
        get => _retentionDays;
        set => SetProperty(ref _retentionDays, value);
    }

    public int MaximumFailureScreenshotsPerPreset
    {
        get => _maximumFailureScreenshotsPerPreset;
        set => SetProperty(ref _maximumFailureScreenshotsPerPreset, value);
    }

    public bool IsStartupEnabled
    {
        get => _isStartupEnabled;
        set => SetProperty(ref _isStartupEnabled, value);
    }

    public string ErrorMessage
    {
        get => _errorMessage;
        private set
        {
            if (SetProperty(ref _errorMessage, value))
            {
                OnPropertyChanged(nameof(HasError));
            }
        }
    }

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

    public string StatusMessage
    {
        get => _statusMessage;
        private set
        {
            if (SetProperty(ref _statusMessage, value))
            {
                OnPropertyChanged(nameof(HasStatus));
            }
        }
    }

    public bool HasStatus => !string.IsNullOrWhiteSpace(StatusMessage);

    public async Task<bool> SaveAsync(CancellationToken cancellationToken = default)
    {
        ErrorMessage = string.Empty;
        StatusMessage = string.Empty;

        if (!ValuesAreValid())
        {
            SetError(InvalidRangeMessage);
            return false;
        }

        var startupChanged = IsStartupEnabled != _registeredAtLoad;
        try
        {
            if (startupChanged)
            {
                ApplyStartupState(IsStartupEnabled);
            }

            var candidate = CreateCandidate();
            await _configurationService.SaveAsync(candidate, cancellationToken);
            CopyConfiguration(candidate, _configuration);
            _registeredAtLoad = IsStartupEnabled;
            StatusMessage = SavedMessage;
            return true;
        }
        catch (Exception exception)
        {
            if (startupChanged)
            {
                TryRestoreStartupState();
            }

            IsStartupEnabled = _registeredAtLoad;
            SetError(exception.Message);
            return false;
        }
    }

    private bool ValuesAreValid() =>
        CountdownSeconds is >= 0 and <= 10 &&
        RetentionDays is >= 1 and <= 3650 &&
        MaximumFailureScreenshotsPerPreset is >= 1 and <= 10000 &&
        Enum.IsDefined(SelectedCloseBehavior) &&
        Enum.IsDefined(SelectedRecordingMode) &&
        Enum.IsDefined(SelectedRecordingPrecision);

    private AppConfiguration CreateCandidate() => new()
    {
        Language = _configuration.Language,
        CloseBehavior = SelectedCloseBehavior,
        Recording = new RecordingConfiguration
        {
            CountdownSeconds = CountdownSeconds,
            DefaultMode = SelectedRecordingMode,
            DefaultPrecision = SelectedRecordingPrecision
        },
        Logs = new LogConfiguration
        {
            RetentionDays = RetentionDays,
            MaximumFailureScreenshotsPerPreset = MaximumFailureScreenshotsPerPreset
        }
    };

    private static void CopyConfiguration(AppConfiguration source, AppConfiguration target)
    {
        target.Language = source.Language;
        target.CloseBehavior = source.CloseBehavior;
        target.Recording.CountdownSeconds = source.Recording.CountdownSeconds;
        target.Recording.DefaultMode = source.Recording.DefaultMode;
        target.Recording.DefaultPrecision = source.Recording.DefaultPrecision;
        target.Logs.RetentionDays = source.Logs.RetentionDays;
        target.Logs.MaximumFailureScreenshotsPerPreset =
            source.Logs.MaximumFailureScreenshotsPerPreset;
    }

    private void ApplyStartupState(bool enabled)
    {
        if (enabled)
        {
            _startupService.Register();
        }
        else
        {
            _startupService.Unregister();
        }
    }

    private void TryRestoreStartupState()
    {
        try
        {
            ApplyStartupState(_registeredAtLoad);
        }
        catch
        {
            // 原始错误更能说明保存失败原因，回滚失败留待用户再次操作。
        }
    }

    private void SetError(string message)
    {
        ErrorMessage = string.IsNullOrWhiteSpace(message) ? "未知错误。" : message;
    }
}
