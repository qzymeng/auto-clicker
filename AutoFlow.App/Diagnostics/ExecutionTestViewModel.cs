using System.Globalization;
using AutoFlow.App.ViewModels;
using AutoFlow.Core.Execution;
using AutoFlow.Core.Localization;

namespace AutoFlow.App.Diagnostics;

public sealed class ExecutionTestViewModel : ObservableObject
{
    private readonly ILocalizationService _localizationService;
    private int _targetClickCount;
    private string _stateText;
    private string _progressText;
    private string _resultText;

    public ExecutionTestViewModel(ILocalizationService localizationService)
    {
        _localizationService = localizationService
            ?? throw new ArgumentNullException(nameof(localizationService));

        WindowTitle = Get("ExecutionTestWindowTitle");
        Heading = Get("ExecutionTestHeading");
        Warning = Get("ExecutionTestWarning");
        Instructions = Get("ExecutionTestInstructions");
        StartButton = Get("ExecutionTestStartButton");
        StartPausedButton = Get("ExecutionTestStartPausedButton");
        PauseButton = Get("ExecutionTestPauseButton");
        ResumeButton = Get("ExecutionTestResumeButton");
        StepButton = Get("ExecutionTestStepButton");
        StopButton = Get("ExecutionTestStopButton");
        MouseTargetButton = Get("ExecutionTestMouseTargetButton");
        TextTargetHeading = Get("ExecutionTestTextTargetHeading");
        ExpectedText = Get("ExecutionTestInjectedText");
        ExpectedTextLabel = Format("ExecutionTestExpectedTextFormat", ExpectedText);
        _stateText = Format("ExecutionTestStateFormat", Get("ExecutionStateIdle"));
        _progressText = Format("ExecutionTestProgressFormat", 0, 0, "-");
        _resultText = Get("ExecutionTestResultIdle");
    }

    public string WindowTitle { get; }

    public string Heading { get; }

    public string Warning { get; }

    public string Instructions { get; }

    public string StartButton { get; }

    public string StartPausedButton { get; }

    public string PauseButton { get; }

    public string ResumeButton { get; }

    public string StepButton { get; }

    public bool IsStepButtonFocusable => false;

    public string StopButton { get; }

    public string MouseTargetButton { get; }

    public string TextTargetHeading { get; }

    public string ExpectedText { get; }

    public string ExpectedTextLabel { get; }

    public string TargetClickCount => Format("ExecutionTestClickCountFormat", _targetClickCount);

    public string StateText
    {
        get => _stateText;
        private set => SetProperty(ref _stateText, value);
    }

    public string ProgressText
    {
        get => _progressText;
        private set => SetProperty(ref _progressText, value);
    }

    public string ResultText
    {
        get => _resultText;
        private set => SetProperty(ref _resultText, value);
    }

    public void Reset()
    {
        _targetClickCount = 0;
        OnPropertyChanged(nameof(TargetClickCount));
        ResultText = Get("ExecutionTestResultRunning");
    }

    public void RecordTargetClick()
    {
        _targetClickCount++;
        OnPropertyChanged(nameof(TargetClickCount));
    }

    public void UpdateSnapshot(ExecutionSnapshot snapshot)
    {
        var stateName = Get($"ExecutionState{snapshot.State}");
        StateText = Format("ExecutionTestStateFormat", stateName);
        ProgressText = Format(
            "ExecutionTestProgressFormat",
            snapshot.CurrentActionIndex,
            snapshot.TotalActionCount,
            snapshot.CurrentActionName ?? "-");
    }

    public void SetResult(ExecutionResult result, string actualText)
    {
        if (result.WasStopped)
        {
            ResultText = Get("ExecutionTestResultStopped");
        }
        else if (result.Succeeded && actualText == ExpectedText && _targetClickCount > 0)
        {
            ResultText = Get("ExecutionTestResultSucceeded");
        }
        else if (result.Succeeded)
        {
            ResultText = Format(
                "ExecutionTestResultMismatchFormat",
                actualText,
                _targetClickCount);
        }
        else
        {
            ResultText = Format("ExecutionTestResultFailedFormat", result.ErrorMessage ?? "-");
        }
    }

    public void SetControlError(Exception exception)
    {
        ResultText = Format("ExecutionTestControlErrorFormat", exception.Message);
    }

    public string GetActionName(string resourceKey) => Get(resourceKey);

    private string Get(string resourceKey) => _localizationService.GetString(resourceKey);

    private string Format(string resourceKey, params object[] arguments)
    {
        return string.Format(CultureInfo.CurrentCulture, Get(resourceKey), arguments);
    }
}
