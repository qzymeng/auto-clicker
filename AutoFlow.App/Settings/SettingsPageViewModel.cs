using System.Windows.Input;
using AutoFlow.App.Editor;
using AutoFlow.App.HotKeys;
using AutoFlow.App.ViewModels;
using AutoFlow.Core.Configuration;
using AutoFlow.Core.Localization;
using AutoFlow.Core.Scheduling;
using AutoFlow.Core.HotKeys;
using AutoFlow.Core.Product;

namespace AutoFlow.App.Settings;

public sealed class SettingsPageViewModel : ObservableObject
{
    private readonly AppConfiguration _configuration;
    private readonly IConfigurationService _configurationService;
    private readonly IBootStartupService _startupService;
    private readonly IHotKeyRegistrationController? _hotKeyController;
    private readonly IDataBackupService? _dataBackupService;
    private readonly Action<string>? _copyText;
    private readonly Action<string>? _openDirectory;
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
        ILocalizationService localizationService,
        IHotKeyRegistrationController? hotKeyController = null,
        ProductDiagnostics? productDiagnostics = null,
        IDataBackupService? dataBackupService = null,
        Action<string>? copyText = null,
        Action<string>? openDirectory = null)
    {
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        _configurationService = configurationService
            ?? throw new ArgumentNullException(nameof(configurationService));
        _startupService = startupService ?? throw new ArgumentNullException(nameof(startupService));
        _hotKeyController = hotKeyController;
        ProductDiagnostics = productDiagnostics;
        _dataBackupService = dataBackupService;
        _copyText = copyText;
        _openDirectory = openDirectory;
        ArgumentNullException.ThrowIfNull(localizationService);

        Heading = localizationService.GetString("SettingsPageHeading");
        Description = localizationService.GetString("SettingsPageDescription");
        GeneralSectionTitle = localizationService.GetString("SettingsGeneralSectionTitle");
        RecordingSectionTitle = localizationService.GetString("SettingsRecordingSectionTitle");
        LogsSectionTitle = localizationService.GetString("SettingsLogsSectionTitle");
        StartupSectionTitle = localizationService.GetString("SettingsStartupSectionTitle");
        HotKeysSectionTitle = localizationService.GetString("SettingsHotKeysSectionTitle");
        HotKeysDescription = localizationService.GetString("SettingsHotKeysDescription");
        ResetHotKeysText = localizationService.GetString("SettingsHotKeysReset");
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
        AboutSectionTitle = localizationService.GetString("SettingsAboutSectionTitle");
        CopyDiagnosticsText = localizationService.GetString("SettingsCopyDiagnostics");
        OpenDataDirectoryText = localizationService.GetString("SettingsOpenDataDirectory");
        CreateBackupText = localizationService.GetString("SettingsCreateBackup");
        DiagnosticsCopiedMessage = localizationService.GetString("SettingsDiagnosticsCopied");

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

        HotKeyItems = configuration.HotKeys.Bindings
            .OrderBy(binding => binding.Command)
            .Select(binding => new HotKeySettingItemViewModel(
                binding,
                localizationService.GetString($"HotKeyCommand{binding.Command}")))
            .ToList();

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
        ResetHotKeysCommand = new RelayCommand(ResetHotKeys);
        CopyDiagnosticsCommand = new RelayCommand(CopyDiagnostics);
        OpenDataDirectoryCommand = new RelayCommand(OpenDataDirectory);
        CreateBackupCommand = new AsyncRelayCommand(CreateBackupAsync);
    }

    public string Heading { get; }
    public string Description { get; }
    public string GeneralSectionTitle { get; }
    public string RecordingSectionTitle { get; }
    public string LogsSectionTitle { get; }
    public string StartupSectionTitle { get; }
    public string HotKeysSectionTitle { get; }
    public string HotKeysDescription { get; }
    public string ResetHotKeysText { get; }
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
    public string AboutSectionTitle { get; }
    public string CopyDiagnosticsText { get; }
    public string OpenDataDirectoryText { get; }
    public string CreateBackupText { get; }
    public string DiagnosticsCopiedMessage { get; }
    public ProductDiagnostics? ProductDiagnostics { get; }
    public bool HasProductDiagnostics => ProductDiagnostics is not null;
    public IReadOnlyList<SettingOption<CloseBehavior>> CloseBehaviorOptions { get; }
    public IReadOnlyList<SettingOption<RecordingMode>> RecordingModeOptions { get; }
    public IReadOnlyList<SettingOption<RecordingPrecision>> RecordingPrecisionOptions { get; }
    public IReadOnlyList<HotKeySettingItemViewModel> HotKeyItems { get; }
    public ICommand SaveCommand { get; }
    public ICommand ResetHotKeysCommand { get; }
    public ICommand CopyDiagnosticsCommand { get; }
    public ICommand OpenDataDirectoryCommand { get; }
    public ICommand CreateBackupCommand { get; }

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

    public void SetHotKeyCaptureActive(bool isActive) =>
        _hotKeyController?.SetCaptureActive(isActive);

    public async Task<bool> SaveAsync(CancellationToken cancellationToken = default)
    {
        ErrorMessage = string.Empty;
        StatusMessage = string.Empty;

        if (!ValuesAreValid())
        {
            SetError(InvalidRangeMessage);
            return false;
        }

        var hotKeyValidation = new HotKeyBindingValidator().Validate(
            HotKeyItems.Select(item => item.ToBinding()).ToArray());
        if (!hotKeyValidation.IsValid)
        {
            SetError(hotKeyValidation.Issues[0].Message);
            return false;
        }

        var startupChanged = IsStartupEnabled != _registeredAtLoad;
        var previousHotKeys = _configuration.HotKeys.Bindings
            .Select(binding => binding.Clone()).ToList();
        var candidateHotKeys = HotKeyItems.Select(item => item.ToBinding()).ToList();
        var hotKeysChanged = !BindingsEqual(previousHotKeys, candidateHotKeys);
        try
        {
            if (startupChanged)
            {
                ApplyStartupState(IsStartupEnabled);
            }

            if (hotKeysChanged)
            {
                _hotKeyController?.Apply(candidateHotKeys);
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

            if (hotKeysChanged)
            {
                TryRestoreHotKeys(previousHotKeys);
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
        },
        HotKeys = new HotKeyConfiguration
        {
            Bindings = HotKeyItems.Select(item => item.ToBinding()).ToList()
        }
    };

    private static void CopyConfiguration(AppConfiguration source, AppConfiguration target)
    {
        target.SchemaVersion = source.SchemaVersion;
        target.Language = source.Language;
        target.CloseBehavior = source.CloseBehavior;
        target.Recording.CountdownSeconds = source.Recording.CountdownSeconds;
        target.Recording.DefaultMode = source.Recording.DefaultMode;
        target.Recording.DefaultPrecision = source.Recording.DefaultPrecision;
        target.Logs.RetentionDays = source.Logs.RetentionDays;
        target.Logs.MaximumFailureScreenshotsPerPreset =
            source.Logs.MaximumFailureScreenshotsPerPreset;
        target.HotKeys.Bindings = source.HotKeys.Bindings
            .Select(binding => binding.Clone()).ToList();
    }

    private void CopyDiagnostics()
    {
        if (ProductDiagnostics is null || _copyText is null)
        {
            return;
        }

        try
        {
            _copyText(ProductDiagnostics.ToClipboardText());
            StatusMessage = DiagnosticsCopiedMessage;
            ErrorMessage = string.Empty;
        }
        catch (Exception exception)
        {
            SetError(exception.Message);
        }
    }

    private void OpenDataDirectory()
    {
        if (ProductDiagnostics is null || _openDirectory is null)
        {
            return;
        }

        try
        {
            _openDirectory(ProductDiagnostics.DataDirectory);
        }
        catch (Exception exception)
        {
            SetError(exception.Message);
        }
    }

    private async Task CreateBackupAsync()
    {
        if (_dataBackupService is null)
        {
            return;
        }

        try
        {
            var result = await _dataBackupService.CreateAsync();
            StatusMessage = $"数据备份已创建：{result.ArchivePath}";
            ErrorMessage = string.Empty;
        }
        catch (Exception exception)
        {
            SetError(exception.Message);
        }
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

    private void ResetHotKeys()
    {
        var defaults = HotKeyDefaults.Create().ToDictionary(binding => binding.Command);
        foreach (var item in HotKeyItems)
        {
            item.Reset(defaults[item.Command]);
        }
    }

    private void TryRestoreHotKeys(IReadOnlyCollection<HotKeyBinding> bindings)
    {
        try
        {
            _hotKeyController?.Apply(bindings);
        }
        catch
        {
            // 原始保存错误优先；恢复失败会在下次设置保存时再次显式报告。
        }
    }

    private static bool BindingsEqual(
        IReadOnlyList<HotKeyBinding> left,
        IReadOnlyList<HotKeyBinding> right) =>
        left.Count == right.Count && left.All(binding => right.Any(other =>
            other.Command == binding.Command &&
            other.Modifiers == binding.Modifiers &&
            other.Key == binding.Key));
}
