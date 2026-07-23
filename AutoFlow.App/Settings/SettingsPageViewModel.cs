using System.IO;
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
    private readonly ILocalizationService _localizationService;
    private readonly IHotKeyRegistrationController? _hotKeyController;
    private readonly IDataBackupService? _dataBackupService;
    private readonly Action<string>? _copyText;
    private readonly Action<string>? _openDirectory;

    // Original values at load time for diff detection
    private string _originalLanguage;
    private CloseBehavior _originalCloseBehavior;
    private int _originalCountdownSeconds;
    private RecordingMode _originalRecordingMode;
    private RecordingPrecision _originalRecordingPrecision;
    private int _originalRetentionDays;
    private int _originalMaximumFailureScreenshotsPerPreset;
    private bool _originalStartupEnabled;
    private bool _originalAdminStartup;
    private List<HotKeyBinding> _originalHotKeyBindings;

    private bool _registeredAtLoad;
    private string _selectedLanguage;
    private CloseBehavior _selectedCloseBehavior;
    private int _countdownSeconds;
    private RecordingMode _selectedRecordingMode;
    private RecordingPrecision _selectedRecordingPrecision;
    private int _retentionDays;
    private int _maximumFailureScreenshotsPerPreset;
    private bool _isStartupEnabled;
    private bool _isAdminStartup;
    private string _errorMessage = string.Empty;
    private string _statusMessage = string.Empty;
    private bool _isDirty;
    private bool _needsRestart;
    private bool _showRestartBanner;
    private bool _isSaving;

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
        _localizationService = localizationService
            ?? throw new ArgumentNullException(nameof(localizationService));
        _hotKeyController = hotKeyController;
        ProductDiagnostics = productDiagnostics;
        _dataBackupService = dataBackupService;
        _copyText = copyText;
        _openDirectory = openDirectory;

        // Labels
        Heading = localizationService.GetString("SettingsPageHeading");
        Description = localizationService.GetString("SettingsPageDescription");
        GeneralSectionTitle = localizationService.GetString("SettingsGeneralSectionTitle");
        LanguageLabel = localizationService.GetString("SettingsLanguageLabel");
        RestartRequiredLabel = localizationService.GetString("SettingsRestartRequired");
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
        HotKeyClearText = localizationService.GetString("SettingsHotKeyClear");
        AboutProductVersionLabel = localizationService.GetString("SettingsAboutProductVersion");
        AboutDataModeLabel = localizationService.GetString("SettingsAboutDataMode");
        AboutDataDirectoryLabel = localizationService.GetString("SettingsAboutDataDirectory");
        AboutRuntimeLabel = localizationService.GetString("SettingsAboutRuntime");
        RestartBannerMessage = localizationService.GetString("SettingsRestartBannerMessage");
        RestartNowText = localizationService.GetString("SettingsRestartNow");
        RestartLaterText = localizationService.GetString("SettingsRestartLater");
        DiscardButtonText = localizationService.GetString("SettingsDiscardButton");

        // Options
        LanguageOptions = localizationService.SupportedCultureNames
            .Select(name => new SettingOption<string>(name, GetLanguageDisplayName(name)))
            .ToList();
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
            .Select(binding =>
            {
                var item = new HotKeySettingItemViewModel(
                    binding,
                    localizationService.GetString($"HotKeyCommand{binding.Command}"));
                item.BindingChanged += () => UpdateDirtyState();
                return item;
            })
            .ToList();

        // Initialize current values from configuration
        _selectedLanguage = configuration.Language;
        _selectedCloseBehavior = configuration.CloseBehavior;
        _countdownSeconds = configuration.Recording.CountdownSeconds;
        _selectedRecordingMode = configuration.Recording.DefaultMode;
        _selectedRecordingPrecision = configuration.Recording.DefaultPrecision;
        _retentionDays = configuration.Logs.RetentionDays;
        _maximumFailureScreenshotsPerPreset = configuration.Logs.MaximumFailureScreenshotsPerPreset;
        _isAdminStartup = configuration.RunAsAdministrator;

        // Save originals for diff detection
        _originalLanguage = configuration.Language;
        _originalCloseBehavior = configuration.CloseBehavior;
        _originalCountdownSeconds = configuration.Recording.CountdownSeconds;
        _originalRecordingMode = configuration.Recording.DefaultMode;
        _originalRecordingPrecision = configuration.Recording.DefaultPrecision;
        _originalRetentionDays = configuration.Logs.RetentionDays;
        _originalMaximumFailureScreenshotsPerPreset = configuration.Logs.MaximumFailureScreenshotsPerPreset;
        _originalAdminStartup = configuration.RunAsAdministrator;
        _originalHotKeyBindings = configuration.HotKeys.Bindings
            .Select(b => b.Clone()).ToList();

        AdminStartupLabel = localizationService.GetString("SettingsAdminStartupLabel");
        AdminStartupDescription = localizationService.GetString("SettingsAdminStartupDescription");

        try
        {
            _registeredAtLoad = startupService.IsRegistered();
            _isStartupEnabled = _registeredAtLoad;
            _originalStartupEnabled = _registeredAtLoad;
        }
        catch (Exception exception)
        {
            SetError(exception.Message);
        }

        // Commands
        SaveCommand = new AsyncRelayCommand(async () => await SaveAsync(), () => IsDirty && !IsSaving);
        DiscardCommand = new RelayCommand(DiscardChanges, () => IsDirty);
        RestartNowCommand = new RelayCommand(RestartNow);
        RestartLaterCommand = new RelayCommand(RestartLater);
        ResetHotKeysCommand = new RelayCommand(ResetHotKeys);
        CopyDiagnosticsCommand = new RelayCommand(CopyDiagnostics);
        OpenDataDirectoryCommand = new RelayCommand(OpenDataDirectory);
        CreateBackupCommand = new AsyncRelayCommand(CreateBackupAsync);

        localizationService.CultureChanged += OnCultureChanged;
    }

    // Labels
    public string Heading { get; private set; }
    public string Description { get; private set; }
    public string GeneralSectionTitle { get; private set; }
    public string LanguageLabel { get; private set; }
    public string RestartRequiredLabel { get; private set; }
    public string RecordingSectionTitle { get; private set; }
    public string LogsSectionTitle { get; private set; }
    public string StartupSectionTitle { get; private set; }
    public string HotKeysSectionTitle { get; private set; }
    public string HotKeysDescription { get; private set; }
    public string ResetHotKeysText { get; private set; }
    public string CloseBehaviorLabel { get; private set; }
    public string CountdownLabel { get; private set; }
    public string RecordingModeLabel { get; private set; }
    public string RecordingPrecisionLabel { get; private set; }
    public string RetentionDaysLabel { get; private set; }
    public string MaximumScreenshotsLabel { get; private set; }
    public string StartupLabel { get; private set; }
    public string StartupDescription { get; private set; }
    public string SaveButtonText { get; private set; }
    public string SavedMessage { get; private set; }
    public string InvalidRangeMessage { get; private set; }
    public string AboutSectionTitle { get; private set; }
    public string CopyDiagnosticsText { get; private set; }
    public string OpenDataDirectoryText { get; private set; }
    public string CreateBackupText { get; private set; }
    public string DiagnosticsCopiedMessage { get; private set; }
    public string HotKeyClearText { get; private set; }
    public string AboutProductVersionLabel { get; private set; }
    public string AboutDataModeLabel { get; private set; }
    public string AboutDataDirectoryLabel { get; private set; }
    public string AboutRuntimeLabel { get; private set; }
    public string AdminStartupLabel { get; private set; }
    public string AdminStartupDescription { get; private set; }
    public string RestartBannerMessage { get; private set; }
    public string RestartNowText { get; private set; }
    public string RestartLaterText { get; private set; }
    public string DiscardButtonText { get; private set; }

    // Options
    public ProductDiagnostics? ProductDiagnostics { get; }
    public bool HasProductDiagnostics => ProductDiagnostics is not null;
    public IReadOnlyList<SettingOption<string>> LanguageOptions { get; }
    public IReadOnlyList<SettingOption<CloseBehavior>> CloseBehaviorOptions { get; private set; }
    public IReadOnlyList<SettingOption<RecordingMode>> RecordingModeOptions { get; private set; }
    public IReadOnlyList<SettingOption<RecordingPrecision>> RecordingPrecisionOptions { get; private set; }
    public IReadOnlyList<HotKeySettingItemViewModel> HotKeyItems { get; private set; }

    // Commands
    public ICommand SaveCommand { get; }
    public ICommand DiscardCommand { get; }
    public ICommand RestartNowCommand { get; }
    public ICommand RestartLaterCommand { get; }
    public ICommand ResetHotKeysCommand { get; }
    public ICommand CopyDiagnosticsCommand { get; }
    public ICommand OpenDataDirectoryCommand { get; }
    public ICommand CreateBackupCommand { get; }

    // State properties
    public bool IsDirty
    {
        get => _isDirty;
        private set
        {
            if (SetProperty(ref _isDirty, value))
            {
                OnPropertyChanged(nameof(HasChanges));
                OnPropertyChanged(nameof(ChangeCountText));
                OnPropertyChanged(nameof(ShowActionBar));
                // Notify commands that CanExecute may have changed
                (SaveCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
                (DiscardCommand as RelayCommand)?.RaiseCanExecuteChanged();
            }
        }
    }

    public bool HasChanges => IsDirty || HasError;
    public bool ShowActionBar => (IsDirty || HasError) && !ShowRestartBanner;

    public string ChangeCountText
    {
        get
        {
            if (!IsDirty) return string.Empty;
            var count = CountChanges();
            return string.Format(
                System.Globalization.CultureInfo.CurrentCulture,
                _localizationService.GetString("SettingsChangeCountFormat"),
                count);
        }
    }

    public bool NeedsRestart
    {
        get => _needsRestart;
        private set => SetProperty(ref _needsRestart, value);
    }

    public bool ShowRestartBanner
    {
        get => _showRestartBanner;
        private set
        {
            if (SetProperty(ref _showRestartBanner, value))
            {
                OnPropertyChanged(nameof(ShowActionBar));
            }
        }
    }

    public bool IsSaving
    {
        get => _isSaving;
        private set
        {
            if (SetProperty(ref _isSaving, value))
            {
                OnPropertyChanged(nameof(SaveButtonText));
            }
        }
    }

    // Restart-required indicators for specific settings
    public bool LanguageNeedsRestart => !string.Equals(SelectedLanguage, _originalLanguage, StringComparison.OrdinalIgnoreCase);
    public bool AdminStartupNeedsRestart => IsAdminStartup && !App.IsRunningAsAdministrator();

    // Editable properties
    public string SelectedLanguage
    {
        get => _selectedLanguage;
        set
        {
            if (SetProperty(ref _selectedLanguage, value))
            {
                UpdateDirtyState();
                OnPropertyChanged(nameof(LanguageNeedsRestart));
            }
        }
    }

    public CloseBehavior SelectedCloseBehavior
    {
        get => _selectedCloseBehavior;
        set { if (SetProperty(ref _selectedCloseBehavior, value)) UpdateDirtyState(); }
    }

    public int CountdownSeconds
    {
        get => _countdownSeconds;
        set { if (SetProperty(ref _countdownSeconds, value)) UpdateDirtyState(); }
    }

    public RecordingMode SelectedRecordingMode
    {
        get => _selectedRecordingMode;
        set { if (SetProperty(ref _selectedRecordingMode, value)) UpdateDirtyState(); }
    }

    public RecordingPrecision SelectedRecordingPrecision
    {
        get => _selectedRecordingPrecision;
        set { if (SetProperty(ref _selectedRecordingPrecision, value)) UpdateDirtyState(); }
    }

    public int RetentionDays
    {
        get => _retentionDays;
        set { if (SetProperty(ref _retentionDays, value)) UpdateDirtyState(); }
    }

    public int MaximumFailureScreenshotsPerPreset
    {
        get => _maximumFailureScreenshotsPerPreset;
        set { if (SetProperty(ref _maximumFailureScreenshotsPerPreset, value)) UpdateDirtyState(); }
    }

    public bool IsStartupEnabled
    {
        get => _isStartupEnabled;
        set { if (SetProperty(ref _isStartupEnabled, value)) UpdateDirtyState(); }
    }

    public bool IsAdminStartup
    {
        get => _isAdminStartup;
        set
        {
            if (SetProperty(ref _isAdminStartup, value))
            {
                UpdateDirtyState();
                OnPropertyChanged(nameof(AdminStartupNeedsRestart));
            }
        }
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

    /// <summary>
    /// Checks if there are unsaved changes and prompts the user.
    /// Returns true if it's safe to proceed (saved or discarded), false if cancelled.
    /// </summary>
    public async Task<bool> ConfirmUnsavedChangesAsync()
    {
        if (!IsDirty)
        {
            return true;
        }

        var result = System.Windows.MessageBox.Show(
            System.Windows.Application.Current.MainWindow,
            _localizationService.GetString("SettingsUnsavedChangesMessage"),
            _localizationService.GetString("SettingsUnsavedChangesTitle"),
            System.Windows.MessageBoxButton.YesNoCancel,
            System.Windows.MessageBoxImage.Warning);

        return result switch
        {
            System.Windows.MessageBoxResult.Yes => await SaveAsync(),
            System.Windows.MessageBoxResult.No => true,
            _ => false
        };
    }

    // Save logic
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

        IsSaving = true;

        var candidateHotKeys = HotKeyItems.Select(item => item.ToBinding()).ToList();
        var hotKeysChanged = !BindingsEqual(_originalHotKeyBindings, candidateHotKeys);
        var startupChanged = IsStartupEnabled != _originalStartupEnabled;
        var adminStartupChanged = IsAdminStartup != _originalAdminStartup;

        try
        {
            // Apply startup changes
            if (adminStartupChanged)
            {
                _startupService.SetRunAsAdmin(IsAdminStartup);
            }
            if (startupChanged || adminStartupChanged)
            {
                ApplyStartupState(IsStartupEnabled);
            }

            // Apply hotkey changes
            if (hotKeysChanged)
            {
                _hotKeyController?.Apply(candidateHotKeys);
            }

            // Determine if restart needed BEFORE updating originals
            var languageChanged = !string.Equals(SelectedLanguage, _originalLanguage, StringComparison.OrdinalIgnoreCase);
            var needsRestart = languageChanged || (IsAdminStartup && !App.IsRunningAsAdministrator());

            // Atomic write JSON
            var candidate = CreateCandidate();
            await _configurationService.SaveAsync(candidate, cancellationToken);
            CopyConfiguration(candidate, _configuration);

            // Update tracking
            _registeredAtLoad = IsStartupEnabled;
            UpdateOriginals();
            IsDirty = false;

            // Show restart banner if needed
            NeedsRestart = needsRestart;
            if (needsRestart)
            {
                ShowRestartBanner = true;
            }

            StatusMessage = SavedMessage;

            return true;
        }
        catch (Exception exception)
        {
            // Rollback
            if (startupChanged)
            {
                TryRestoreStartupState();
            }
            if (hotKeysChanged)
            {
                TryRestoreHotKeys(_originalHotKeyBindings);
            }
            IsStartupEnabled = _originalStartupEnabled;
            SetError(exception.Message);
            return false;
        }
        finally
        {
            IsSaving = false;
        }
    }

    // Discard changes
    private void DiscardChanges()
    {
        SelectedLanguage = _originalLanguage;
        SelectedCloseBehavior = _originalCloseBehavior;
        CountdownSeconds = _originalCountdownSeconds;
        SelectedRecordingMode = _originalRecordingMode;
        SelectedRecordingPrecision = _originalRecordingPrecision;
        RetentionDays = _originalRetentionDays;
        MaximumFailureScreenshotsPerPreset = _originalMaximumFailureScreenshotsPerPreset;
        IsStartupEnabled = _originalStartupEnabled;
        IsAdminStartup = _originalAdminStartup;

        // Restore hotkeys
        var restoredItems = _originalHotKeyBindings
            .OrderBy(binding => binding.Command)
            .Select(binding => new HotKeySettingItemViewModel(
                binding,
                _localizationService.GetString($"HotKeyCommand{binding.Command}")))
            .ToList();
        HotKeyItems = restoredItems;
        OnPropertyChanged(nameof(HotKeyItems));

        IsDirty = false;
        ShowRestartBanner = false;
        ErrorMessage = string.Empty;
        StatusMessage = string.Empty;
    }

    // Restart handlers
    private void RestartNow()
    {
        RestartApplication(asAdmin: IsAdminStartup && !App.IsRunningAsAdministrator());
    }

    private void RestartLater()
    {
        ShowRestartBanner = false;
    }

    // Dirty state detection
    private void UpdateDirtyState()
    {
        IsDirty = HasAnyChange();
        OnPropertyChanged(nameof(ChangeCountText));
        OnPropertyChanged(nameof(LanguageNeedsRestart));
        OnPropertyChanged(nameof(AdminStartupNeedsRestart));
        // Clear error when user makes changes
        if (IsDirty)
        {
            ErrorMessage = string.Empty;
        }
    }

    private bool HasAnyChange()
    {
        if (!string.Equals(_selectedLanguage, _originalLanguage, StringComparison.OrdinalIgnoreCase)) return true;
        if (_selectedCloseBehavior != _originalCloseBehavior) return true;
        if (_countdownSeconds != _originalCountdownSeconds) return true;
        if (_selectedRecordingMode != _originalRecordingMode) return true;
        if (_selectedRecordingPrecision != _originalRecordingPrecision) return true;
        if (_retentionDays != _originalRetentionDays) return true;
        if (_maximumFailureScreenshotsPerPreset != _originalMaximumFailureScreenshotsPerPreset) return true;
        if (_isStartupEnabled != _originalStartupEnabled) return true;
        if (_isAdminStartup != _originalAdminStartup) return true;
        if (!BindingsEqual(_originalHotKeyBindings, HotKeyItems.Select(i => i.ToBinding()).ToList())) return true;
        return false;
    }

    private int CountChanges()
    {
        var count = 0;
        if (!string.Equals(_selectedLanguage, _originalLanguage, StringComparison.OrdinalIgnoreCase)) count++;
        if (_selectedCloseBehavior != _originalCloseBehavior) count++;
        if (_countdownSeconds != _originalCountdownSeconds) count++;
        if (_selectedRecordingMode != _originalRecordingMode) count++;
        if (_selectedRecordingPrecision != _originalRecordingPrecision) count++;
        if (_retentionDays != _originalRetentionDays) count++;
        if (_maximumFailureScreenshotsPerPreset != _originalMaximumFailureScreenshotsPerPreset) count++;
        if (_isStartupEnabled != _originalStartupEnabled) count++;
        if (_isAdminStartup != _originalAdminStartup) count++;
        if (!BindingsEqual(_originalHotKeyBindings, HotKeyItems.Select(i => i.ToBinding()).ToList())) count++;
        return count;
    }

    private void UpdateOriginals()
    {
        _originalLanguage = _selectedLanguage;
        _originalCloseBehavior = _selectedCloseBehavior;
        _originalCountdownSeconds = _countdownSeconds;
        _originalRecordingMode = _selectedRecordingMode;
        _originalRecordingPrecision = _selectedRecordingPrecision;
        _originalRetentionDays = _retentionDays;
        _originalMaximumFailureScreenshotsPerPreset = _maximumFailureScreenshotsPerPreset;
        _originalStartupEnabled = _isStartupEnabled;
        _originalAdminStartup = _isAdminStartup;
        _originalHotKeyBindings = HotKeyItems.Select(i => i.ToBinding()).ToList();
    }

    // Validation
    private bool ValuesAreValid() =>
        CountdownSeconds is >= 0 and <= 10 &&
        RetentionDays is >= 1 and <= 3650 &&
        MaximumFailureScreenshotsPerPreset is >= 1 and <= 10000 &&
        Enum.IsDefined(SelectedCloseBehavior) &&
        Enum.IsDefined(SelectedRecordingMode) &&
        Enum.IsDefined(SelectedRecordingPrecision);

    // Helpers
    private static string GetLanguageDisplayName(string cultureName) => cultureName switch
    {
        "zh-CN" => "简体中文",
        "en-US" => "English",
        _ => cultureName
    };

    private AppConfiguration CreateCandidate() => new()
    {
        Language = SelectedLanguage,
        CloseBehavior = SelectedCloseBehavior,
        RunAsAdministrator = IsAdminStartup,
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
        target.RunAsAdministrator = source.RunAsAdministrator;
        target.Recording.CountdownSeconds = source.Recording.CountdownSeconds;
        target.Recording.DefaultMode = source.Recording.DefaultMode;
        target.Recording.DefaultPrecision = source.Recording.DefaultPrecision;
        target.Logs.RetentionDays = source.Logs.RetentionDays;
        target.Logs.MaximumFailureScreenshotsPerPreset = source.Logs.MaximumFailureScreenshotsPerPreset;
        target.HotKeys.Bindings = source.HotKeys.Bindings
            .Select(binding => binding.Clone()).ToList();
    }

    private void CopyDiagnostics()
    {
        if (ProductDiagnostics is null || _copyText is null) return;
        try
        {
            _copyText(ProductDiagnostics.ToClipboardText());
            StatusMessage = DiagnosticsCopiedMessage;
            ErrorMessage = string.Empty;
        }
        catch (Exception exception) { SetError(exception.Message); }
    }

    private void OpenDataDirectory()
    {
        if (ProductDiagnostics is null || _openDirectory is null) return;
        try { _openDirectory(ProductDiagnostics.DataDirectory); }
        catch (Exception exception) { SetError(exception.Message); }
    }

    private async Task CreateBackupAsync()
    {
        if (_dataBackupService is null) return;
        try
        {
            var result = await _dataBackupService.CreateAsync();
            StatusMessage = $"数据备份已创建：{result.ArchivePath}";
            ErrorMessage = string.Empty;
        }
        catch (Exception exception) { SetError(exception.Message); }
    }

    private void ApplyStartupState(bool enabled)
    {
        if (enabled) _startupService.Register();
        else _startupService.Unregister();
    }

    private void TryRestoreStartupState()
    {
        try { ApplyStartupState(_registeredAtLoad); }
        catch { /* Original save error takes priority */ }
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
        UpdateDirtyState();
    }

    private void TryRestoreHotKeys(IReadOnlyCollection<HotKeyBinding> bindings)
    {
        try { _hotKeyController?.Apply(bindings); }
        catch { /* Original save error takes priority */ }
    }

    private static bool BindingsEqual(
        IReadOnlyList<HotKeyBinding> left,
        IReadOnlyList<HotKeyBinding> right) =>
        left.Count == right.Count && left.All(binding => right.Any(other =>
            other.Command == binding.Command &&
            other.Modifiers == binding.Modifiers &&
            other.Key == binding.Key));

    private static void RestartApplication(bool asAdmin = false)
    {
        var exePath = System.Diagnostics.Process.GetCurrentProcess().MainModule?.FileName;
        if (exePath is not null)
        {
            // Clean up session marker before restart
            try
            {
                if (App.SessionMarkerPath is not null && File.Exists(App.SessionMarkerPath))
                {
                    File.Delete(App.SessionMarkerPath);
                }
            }
            catch { /* Best effort */ }

            var startInfo = new System.Diagnostics.ProcessStartInfo(exePath)
            {
                UseShellExecute = true
            };
            if (asAdmin) startInfo.Verb = "runas";
            System.Windows.Application.Current.Shutdown();
            System.Diagnostics.Process.Start(startInfo);
        }
    }

    private void OnCultureChanged()
    {
        var loc = _localizationService;
        Heading = loc.GetString("SettingsPageHeading");
        Description = loc.GetString("SettingsPageDescription");
        GeneralSectionTitle = loc.GetString("SettingsGeneralSectionTitle");
        LanguageLabel = loc.GetString("SettingsLanguageLabel");
        RestartRequiredLabel = loc.GetString("SettingsRestartRequired");
        RecordingSectionTitle = loc.GetString("SettingsRecordingSectionTitle");
        LogsSectionTitle = loc.GetString("SettingsLogsSectionTitle");
        StartupSectionTitle = loc.GetString("SettingsStartupSectionTitle");
        HotKeysSectionTitle = loc.GetString("SettingsHotKeysSectionTitle");
        HotKeysDescription = loc.GetString("SettingsHotKeysDescription");
        ResetHotKeysText = loc.GetString("SettingsHotKeysReset");
        CloseBehaviorLabel = loc.GetString("SettingsCloseBehaviorLabel");
        CountdownLabel = loc.GetString("SettingsCountdownLabel");
        RecordingModeLabel = loc.GetString("SettingsRecordingModeLabel");
        RecordingPrecisionLabel = loc.GetString("SettingsRecordingPrecisionLabel");
        RetentionDaysLabel = loc.GetString("SettingsRetentionDaysLabel");
        MaximumScreenshotsLabel = loc.GetString("SettingsMaximumScreenshotsLabel");
        StartupLabel = loc.GetString("SettingsStartupLabel");
        StartupDescription = loc.GetString("SettingsStartupDescription");
        SaveButtonText = loc.GetString("SettingsSaveButton");
        SavedMessage = loc.GetString("SettingsSavedMessage");
        InvalidRangeMessage = loc.GetString("SettingsInvalidRangeMessage");
        AboutSectionTitle = loc.GetString("SettingsAboutSectionTitle");
        CopyDiagnosticsText = loc.GetString("SettingsCopyDiagnostics");
        OpenDataDirectoryText = loc.GetString("SettingsOpenDataDirectory");
        CreateBackupText = loc.GetString("SettingsCreateBackup");
        DiagnosticsCopiedMessage = loc.GetString("SettingsDiagnosticsCopied");
        HotKeyClearText = loc.GetString("SettingsHotKeyClear");
        AboutProductVersionLabel = loc.GetString("SettingsAboutProductVersion");
        AboutDataModeLabel = loc.GetString("SettingsAboutDataMode");
        AboutDataDirectoryLabel = loc.GetString("SettingsAboutDataDirectory");
        AboutRuntimeLabel = loc.GetString("SettingsAboutRuntime");
        AdminStartupLabel = loc.GetString("SettingsAdminStartupLabel");
        AdminStartupDescription = loc.GetString("SettingsAdminStartupDescription");
        RestartBannerMessage = loc.GetString("SettingsRestartBannerMessage");
        RestartNowText = loc.GetString("SettingsRestartNow");
        RestartLaterText = loc.GetString("SettingsRestartLater");
        DiscardButtonText = loc.GetString("SettingsDiscardButton");

        CloseBehaviorOptions =
        [
            new(CloseBehavior.Exit, loc.GetString("SettingsCloseExit")),
            new(CloseBehavior.MinimizeToTray, loc.GetString("SettingsCloseToTray"))
        ];
        RecordingModeOptions =
        [
            new(RecordingMode.KeyPositions, loc.GetString("RecordingModeKeyPositions")),
            new(RecordingMode.FullTrajectory, loc.GetString("RecordingModeFullTrajectory"))
        ];
        RecordingPrecisionOptions =
        [
            new(RecordingPrecision.High, loc.GetString("SettingsPrecisionHigh")),
            new(RecordingPrecision.Standard, loc.GetString("SettingsPrecisionStandard")),
            new(RecordingPrecision.Low, loc.GetString("SettingsPrecisionLow"))
        ];

        // Notify all properties
        OnPropertyChanged(nameof(Heading));
        OnPropertyChanged(nameof(Description));
        OnPropertyChanged(nameof(GeneralSectionTitle));
        OnPropertyChanged(nameof(LanguageLabel));
        OnPropertyChanged(nameof(RestartRequiredLabel));
        OnPropertyChanged(nameof(RecordingSectionTitle));
        OnPropertyChanged(nameof(LogsSectionTitle));
        OnPropertyChanged(nameof(StartupSectionTitle));
        OnPropertyChanged(nameof(HotKeysSectionTitle));
        OnPropertyChanged(nameof(HotKeysDescription));
        OnPropertyChanged(nameof(ResetHotKeysText));
        OnPropertyChanged(nameof(CloseBehaviorLabel));
        OnPropertyChanged(nameof(CountdownLabel));
        OnPropertyChanged(nameof(RecordingModeLabel));
        OnPropertyChanged(nameof(RecordingPrecisionLabel));
        OnPropertyChanged(nameof(RetentionDaysLabel));
        OnPropertyChanged(nameof(MaximumScreenshotsLabel));
        OnPropertyChanged(nameof(StartupLabel));
        OnPropertyChanged(nameof(StartupDescription));
        OnPropertyChanged(nameof(SaveButtonText));
        OnPropertyChanged(nameof(SavedMessage));
        OnPropertyChanged(nameof(InvalidRangeMessage));
        OnPropertyChanged(nameof(AboutSectionTitle));
        OnPropertyChanged(nameof(CopyDiagnosticsText));
        OnPropertyChanged(nameof(OpenDataDirectoryText));
        OnPropertyChanged(nameof(CreateBackupText));
        OnPropertyChanged(nameof(DiagnosticsCopiedMessage));
        OnPropertyChanged(nameof(HotKeyClearText));
        OnPropertyChanged(nameof(AboutProductVersionLabel));
        OnPropertyChanged(nameof(AboutDataModeLabel));
        OnPropertyChanged(nameof(AboutDataDirectoryLabel));
        OnPropertyChanged(nameof(AboutRuntimeLabel));
        OnPropertyChanged(nameof(AdminStartupLabel));
        OnPropertyChanged(nameof(AdminStartupDescription));
        OnPropertyChanged(nameof(RestartBannerMessage));
        OnPropertyChanged(nameof(RestartNowText));
        OnPropertyChanged(nameof(RestartLaterText));
        OnPropertyChanged(nameof(DiscardButtonText));
        OnPropertyChanged(nameof(CloseBehaviorOptions));
        OnPropertyChanged(nameof(RecordingModeOptions));
        OnPropertyChanged(nameof(RecordingPrecisionOptions));
    }
}
