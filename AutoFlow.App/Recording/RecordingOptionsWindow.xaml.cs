using System.Windows;
using AutoFlow.App.Editor;
using AutoFlow.Core.Configuration;
using AutoFlow.Core.Localization;
using AutoFlow.Core.Recording;

namespace AutoFlow.App.Recording;

public partial class RecordingOptionsWindow : Window
{
    public RecordingOptionsWindow(
        Window owner,
        ILocalizationService localizationService,
        RecordingConfiguration configuration,
        string? warningText = null)
    {
        ArgumentNullException.ThrowIfNull(owner);
        ArgumentNullException.ThrowIfNull(localizationService);
        ArgumentNullException.ThrowIfNull(configuration);

        InitializeComponent();
        Owner = owner;
        WindowTitle = localizationService.GetString("RecordingOptionsWindowTitle");
        Heading = localizationService.GetString("RecordingOptionsHeading");
        Description = localizationService.GetString("RecordingOptionsDescription");
        ModeLabel = localizationService.GetString("RecordingTestModeLabel");
        PrecisionLabel = localizationService.GetString("RecordingTestPrecisionLabel");
        StartButtonText = localizationService.GetString("RecordingOptionsContinueButton");
        CancelButtonText = localizationService.GetString("PresetCancelButton");
        WarningText = warningText ?? string.Empty;
        WarningVisibility = string.IsNullOrWhiteSpace(warningText)
            ? Visibility.Collapsed
            : Visibility.Visible;
        Modes =
        [
            new(RecordingMode.KeyPositions, localizationService.GetString("RecordingModeKeyPositions")),
            new(RecordingMode.FullTrajectory, localizationService.GetString("RecordingModeFullTrajectory"))
        ];
        Precisions =
        [
            new(RecordingPrecision.High, localizationService.GetString("RecordingPrecisionHigh")),
            new(RecordingPrecision.Standard, localizationService.GetString("RecordingPrecisionStandard")),
            new(RecordingPrecision.Low, localizationService.GetString("RecordingPrecisionLow"))
        ];
        SelectedMode = configuration.DefaultMode;
        SelectedPrecision = configuration.DefaultPrecision;
        DataContext = this;
    }

    public string WindowTitle { get; }

    public string Heading { get; }

    public string Description { get; }

    public string ModeLabel { get; }

    public string PrecisionLabel { get; }

    public string StartButtonText { get; }

    public string CancelButtonText { get; }

    public string WarningText { get; }

    public Visibility WarningVisibility { get; }

    public IReadOnlyList<EditorOption<RecordingMode>> Modes { get; }

    public IReadOnlyList<EditorOption<RecordingPrecision>> Precisions { get; }

    public RecordingMode SelectedMode { get; set; }

    public RecordingPrecision SelectedPrecision { get; set; }

    public RecordingOptions SelectedOptions => new(SelectedMode, SelectedPrecision);

    private void OnStartClick(object sender, RoutedEventArgs e) => DialogResult = true;

    private void OnCancelClick(object sender, RoutedEventArgs e) => DialogResult = false;
}
