using System.Globalization;
using System.Windows;
using AutoFlow.Core.Localization;

namespace AutoFlow.App.Recording;

public partial class RecordingStatusWindow : Window
{
    private readonly string _elapsedFormat;
    private readonly string _eventCountFormat;

    public RecordingStatusWindow(ILocalizationService localizationService)
    {
        ArgumentNullException.ThrowIfNull(localizationService);
        InitializeComponent();
        RecordingLabel = localizationService.GetString("RecordingStatusLabel");
        StopButtonText = localizationService.GetString("RecordingStatusStopButton");
        _elapsedFormat = localizationService.GetString("RecordingStatusElapsedFormat");
        _eventCountFormat = localizationService.GetString("RecordingStatusEventCountFormat");
        DataContext = this;
        Update(TimeSpan.Zero, 0);
    }

    public event EventHandler? StopRequested;

    public string StopButtonText { get; }

    public string RecordingLabel { get; }

    public void Update(TimeSpan elapsed, long actionCount)
    {
        ElapsedText.Text = string.Format(
            CultureInfo.CurrentCulture,
            _elapsedFormat,
            (int)elapsed.TotalHours,
            elapsed.Minutes,
            elapsed.Seconds);
        ActionCountText.Text = string.Format(
            CultureInfo.CurrentCulture,
            _eventCountFormat,
            actionCount);
    }

    public void UpdateCompatibility(string? message, bool isError)
    {
        CompatibilityText.Text = message ?? string.Empty;
        CompatibilityText.Foreground = new System.Windows.Media.SolidColorBrush(
            (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(
                isError ? "#FFD93025" : "#FF008A58"));
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        var workArea = SystemParameters.WorkArea;
        Left = workArea.Left + (workArea.Width - ActualWidth) / 2;
        Top = workArea.Top + 12;
    }

    private void OnStopClick(object sender, RoutedEventArgs e) =>
        StopRequested?.Invoke(this, EventArgs.Empty);

    private void OnDragAreaMouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (e.LeftButton == System.Windows.Input.MouseButtonState.Pressed)
        {
            DragMove();
        }
    }
}
