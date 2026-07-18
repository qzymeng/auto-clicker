using System.Globalization;
using AutoFlow.App.ViewModels;
using AutoFlow.Core.Localization;

namespace AutoFlow.App.Diagnostics;

public sealed class InputTestViewModel : ObservableObject
{
    private readonly ILocalizationService _localizationService;
    private int _mouseClickCount;
    private string _mouseStatus;
    private string _keyboardStatus;

    public InputTestViewModel(ILocalizationService localizationService)
    {
        _localizationService = localizationService
            ?? throw new ArgumentNullException(nameof(localizationService));

        WindowTitle = Get("InputTestWindowTitle");
        Heading = Get("InputTestHeading");
        Warning = Get("InputTestWarning");
        MouseHeading = Get("MouseTestHeading");
        MouseDescription = Get("MouseTestDescription");
        RunMouseTestButton = Get("RunMouseTestButton");
        MouseTargetButton = Get("MouseTargetButton");
        KeyboardHeading = Get("KeyboardTestHeading");
        KeyboardDescription = Get("KeyboardTestDescription");
        RunKeyboardTestButton = Get("RunKeyboardTestButton");
        KeyboardTestPlaceholder = Get("KeyboardTestPlaceholder");
        _mouseStatus = Get("MouseTestIdle");
        _keyboardStatus = Get("KeyboardTestIdle");
    }

    public string WindowTitle { get; }

    public string Heading { get; }

    public string Warning { get; }

    public string MouseHeading { get; }

    public string MouseDescription { get; }

    public string RunMouseTestButton { get; }

    public string MouseTargetButton { get; }

    public string KeyboardHeading { get; }

    public string KeyboardDescription { get; }

    public string RunKeyboardTestButton { get; }

    public string KeyboardTestPlaceholder { get; }

    public string MouseTargetNotClickedError => Get("MouseTargetNotClickedError");

    public string MouseClickCount => Format("MouseClickCountFormat", _mouseClickCount);

    public string MouseStatus
    {
        get => _mouseStatus;
        private set => SetProperty(ref _mouseStatus, value);
    }

    public string KeyboardStatus
    {
        get => _keyboardStatus;
        private set => SetProperty(ref _keyboardStatus, value);
    }

    public int MouseClickCountValue => _mouseClickCount;

    public void SetMouseCountdown(int seconds)
    {
        MouseStatus = Format("MouseTestCountdownFormat", seconds);
    }

    public void RecordMouseClick()
    {
        _mouseClickCount++;
        OnPropertyChanged(nameof(MouseClickCount));
    }

    public void SetMouseCompleted()
    {
        MouseStatus = Get("MouseTestCompleted");
    }

    public void SetMouseFailed(Exception exception)
    {
        MouseStatus = Format("MouseTestFailedFormat", exception.Message);
    }

    public void SetKeyboardCompleted(string actualText)
    {
        KeyboardStatus = Format("KeyboardTestCompletedFormat", actualText);
    }

    public void SetKeyboardFailed(Exception exception)
    {
        KeyboardStatus = Format("KeyboardTestFailedFormat", exception.Message);
    }

    private string Get(string resourceKey) => _localizationService.GetString(resourceKey);

    private string Format(string resourceKey, params object[] arguments)
    {
        return string.Format(CultureInfo.CurrentCulture, Get(resourceKey), arguments);
    }
}
