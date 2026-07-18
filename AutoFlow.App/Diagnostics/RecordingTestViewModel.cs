using System.Collections.ObjectModel;
using System.Globalization;
using AutoFlow.App.Editor;
using AutoFlow.App.ViewModels;
using AutoFlow.Core.Automation.Models;
using AutoFlow.Core.Configuration;
using AutoFlow.Core.Localization;
using AutoFlow.Core.Recording;

namespace AutoFlow.App.Diagnostics;

public sealed class RecordingTestViewModel : ObservableObject
{
    private readonly ILocalizationService _localizationService;
    private bool _isRecording;
    private RecordingMode _selectedMode = RecordingMode.KeyPositions;
    private RecordingPrecision _selectedPrecision = RecordingPrecision.Standard;
    private string _status;
    private string _rawEventSummary = string.Empty;

    public RecordingTestViewModel(ILocalizationService localizationService)
    {
        _localizationService = localizationService
            ?? throw new ArgumentNullException(nameof(localizationService));
        WindowTitle = Get("RecordingTestWindowTitle");
        Heading = Get("RecordingTestHeading");
        Warning = Get("RecordingTestWarning");
        ModeLabel = Get("RecordingTestModeLabel");
        PrecisionLabel = Get("RecordingTestPrecisionLabel");
        StartButtonText = Get("RecordingTestStartButton");
        StopButtonText = Get("RecordingTestStopButton");
        ShortcutHint = Get("RecordingTestShortcutHint");
        ResultsHeading = Get("RecordingTestResultsHeading");
        PermissionBoundaryTitle = Get("RecordingPermissionBoundaryTitle");
        _status = Get("RecordingTestReadyStatus");
        Modes =
        [
            new(RecordingMode.KeyPositions, Get("RecordingModeKeyPositions")),
            new(RecordingMode.FullTrajectory, Get("RecordingModeFullTrajectory"))
        ];
        Precisions =
        [
            new(RecordingPrecision.High, Get("RecordingPrecisionHigh")),
            new(RecordingPrecision.Standard, Get("RecordingPrecisionStandard")),
            new(RecordingPrecision.Low, Get("RecordingPrecisionLow"))
        ];
    }

    public ObservableCollection<string> Results { get; } = [];

    public IReadOnlyList<EditorOption<RecordingMode>> Modes { get; }

    public IReadOnlyList<EditorOption<RecordingPrecision>> Precisions { get; }

    public string WindowTitle { get; }

    public string Heading { get; }

    public string Warning { get; }

    public string ModeLabel { get; }

    public string PrecisionLabel { get; }

    public string StartButtonText { get; }

    public string StopButtonText { get; }

    public string ShortcutHint { get; }

    public string ResultsHeading { get; }

    public string PermissionBoundaryTitle { get; }

    public RecordingMode SelectedMode
    {
        get => _selectedMode;
        set => SetProperty(ref _selectedMode, value);
    }

    public RecordingPrecision SelectedPrecision
    {
        get => _selectedPrecision;
        set => SetProperty(ref _selectedPrecision, value);
    }

    public bool IsRecording
    {
        get => _isRecording;
        private set
        {
            if (SetProperty(ref _isRecording, value))
            {
                OnPropertyChanged(nameof(CanStart));
                OnPropertyChanged(nameof(CanStop));
            }
        }
    }

    public bool CanStart => !IsRecording;

    public bool CanStop => IsRecording;

    public string Status
    {
        get => _status;
        private set => SetProperty(ref _status, value);
    }

    public string RawEventSummary
    {
        get => _rawEventSummary;
        private set => SetProperty(ref _rawEventSummary, value);
    }

    public void SetRecording()
    {
        Results.Clear();
        RawEventSummary = string.Empty;
        IsRecording = true;
        Status = Get("RecordingTestRecordingStatus");
    }

    public void SetCompleted(
        IReadOnlyList<RawInputEvent> rawEvents,
        long droppedEventCount,
        IReadOnlyList<AutomationAction> actions)
    {
        IsRecording = false;
        Status = string.Format(
            CultureInfo.CurrentCulture,
            Get("RecordingTestCompletedStatusFormat"),
            rawEvents.Count,
            actions.Count,
            droppedEventCount);
        RawEventSummary = string.Format(
            CultureInfo.CurrentCulture,
            Get("RecordingTestRawSummaryFormat"),
            rawEvents.Count(input => input.Kind == RawInputEventKind.MouseButtonDown),
            rawEvents.Count(input => input.Kind == RawInputEventKind.MouseButtonUp),
            rawEvents.Count(input => input.Kind == RawInputEventKind.MouseMove),
            rawEvents.Count(input => input.Kind == RawInputEventKind.MouseWheel),
            rawEvents.Count(input => input.Kind == RawInputEventKind.KeyDown),
            rawEvents.Count(input => input.Kind == RawInputEventKind.KeyUp),
            rawEvents.Count(input => input.IsInjected),
            rawEvents.Count(input => input.IsAutoFlowInjected));
        Results.Clear();

        for (var index = 0; index < actions.Count; index++)
        {
            var action = actions[index];
            Results.Add(string.Format(
                CultureInfo.CurrentCulture,
                Get("RecordingTestResultFormat"),
                index + 1,
                action.Name,
                action.BeforeWait.DurationMs));
        }
    }

    public void SetFailed(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        IsRecording = false;
        RawEventSummary = string.Empty;
        Status = string.Format(
            CultureInfo.CurrentCulture,
            Get("RecordingTestFailedStatusFormat"),
            exception.Message);
    }

    public string FormatPermissionBoundaryMessage(string processName) =>
        string.Format(
            CultureInfo.CurrentCulture,
            Get("RecordingPermissionBoundaryMessageFormat"),
            processName);

    private string Get(string key) => _localizationService.GetString(key);
}
