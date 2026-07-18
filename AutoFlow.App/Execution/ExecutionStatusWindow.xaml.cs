using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using AutoFlow.Core.Displays;
using AutoFlow.Core.Execution;
using AutoFlow.Core.Localization;
using AutoFlow.Windows.Displays;
using AutoFlow.Windows.Windows;

namespace AutoFlow.App.Execution;

public partial class ExecutionStatusWindow : Window
{
    private readonly ILocalizationService _localizationService;
    private readonly NativeWindowBoundsService _windowBoundsService;
    private readonly NativeNoActivateWindowService _noActivateWindowService;
    private readonly IReadOnlyList<DisplayMonitorSnapshot> _monitors;

    public ExecutionStatusWindow(
        ILocalizationService localizationService,
        NativeWindowBoundsService windowBoundsService,
        NativeNoActivateWindowService noActivateWindowService,
        IReadOnlyList<DisplayMonitorSnapshot> monitors)
    {
        _localizationService = localizationService
            ?? throw new ArgumentNullException(nameof(localizationService));
        _windowBoundsService = windowBoundsService
            ?? throw new ArgumentNullException(nameof(windowBoundsService));
        _noActivateWindowService = noActivateWindowService
            ?? throw new ArgumentNullException(nameof(noActivateWindowService));
        _monitors = monitors ?? throw new ArgumentNullException(nameof(monitors));

        InitializeComponent();
        HeadingText.Text = Get("ExecutionFloatingHeading");
        PauseButton.Content = Get("ExecutionPauseButton");
        ResumeButton.Content = Get("ExecutionResumeButton");
        StepButton.Content = Get("ExecutionStepButton");
        StopButton.Content = Get("ExecutionStopButton");
        SourceInitialized += OnSourceInitialized;
    }

    public event EventHandler? PauseRequested;

    public event EventHandler? ResumeRequested;

    public event EventHandler? StepRequested;

    public event EventHandler? StopRequested;

    public ScreenRectangle ScreenBounds
    {
        get
        {
            var bounds = _windowBoundsService.GetBounds(new WindowInteropHelper(this).Handle);
            return new ScreenRectangle(bounds.Left, bounds.Top, bounds.Width, bounds.Height);
        }
    }

    public void UpdateSnapshot(ExecutionSnapshot snapshot, string? fallbackNotice = null)
    {
        StateText.Text = string.Format(
            CultureInfo.CurrentCulture,
            Get("ExecutionStateDisplayFormat"),
            Get($"ExecutionState{snapshot.State}"));
        ProgressText.Text = string.Format(
            CultureInfo.CurrentCulture,
            Get("ExecutionProgressFormat"),
            snapshot.CurrentActionIndex,
            snapshot.TotalActionCount);
        LoopText.Text = string.Format(
            CultureInfo.CurrentCulture,
            Get("ExecutionLoopFormat"),
            snapshot.CurrentLoopIndex);
        ActionText.Text = string.Format(
            CultureInfo.CurrentCulture,
            Get("ExecutionCurrentActionFormat"),
            string.IsNullOrWhiteSpace(snapshot.CurrentActionName)
                ? Get("ExecutionNoCurrentAction")
                : snapshot.CurrentActionName);
        ElapsedText.Text = string.Format(
            CultureInfo.CurrentCulture,
            Get("ExecutionElapsedFormat"),
            snapshot.Elapsed.ToString(@"hh\:mm\:ss", CultureInfo.InvariantCulture));
        NoticeText.Text = snapshot.StatusMessage ?? fallbackNotice ?? string.Empty;
        var progressMaximum = Math.Max(1, snapshot.TotalActionCount);
        ExecutionProgressBar.Maximum = progressMaximum;
        ExecutionProgressBar.Value = Math.Clamp(
            snapshot.CurrentActionIndex,
            0,
            progressMaximum);
        UpdateStateBadge(snapshot.State);

        PauseButton.IsEnabled = snapshot.State == ExecutionState.Running;
        ResumeButton.IsEnabled = snapshot.State == ExecutionState.Paused;
        StepButton.IsEnabled = snapshot.State == ExecutionState.Paused;
        StopButton.IsEnabled = snapshot.State is
            ExecutionState.Starting or ExecutionState.Running or ExecutionState.Paused or
            ExecutionState.WaitingForTarget or ExecutionState.Stopping;
    }

    public void MoveTo(ScreenRectangle bounds)
    {
        _windowBoundsService.SetBounds(
            new WindowInteropHelper(this).Handle,
            bounds.Left,
            bounds.Top,
            bounds.Width,
            bounds.Height);
    }

    public void HideForAction() => Hide();

    public void RestoreAfterAction()
    {
        if (!IsVisible)
        {
            Show();
        }
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        var handle = new WindowInteropHelper(this).Handle;
        _noActivateWindowService.Apply(handle);
        if (_monitors.Count == 0)
        {
            return;
        }

        var monitor = _monitors[0];
        const int width = 680;
        const int height = 230;
        _windowBoundsService.SetBounds(
            handle,
            monitor.Left + monitor.Width - width - 20,
            monitor.Top + 20,
            width,
            height);
    }

    private void OnDragHandleMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left)
        {
            DragMove();
        }
    }

    private void OnPauseClick(object sender, RoutedEventArgs e) =>
        PauseRequested?.Invoke(this, EventArgs.Empty);

    private void OnResumeClick(object sender, RoutedEventArgs e) =>
        ResumeRequested?.Invoke(this, EventArgs.Empty);

    private void OnStepClick(object sender, RoutedEventArgs e) =>
        StepRequested?.Invoke(this, EventArgs.Empty);

    private void OnStopClick(object sender, RoutedEventArgs e) =>
        StopRequested?.Invoke(this, EventArgs.Empty);

    private void UpdateStateBadge(ExecutionState state)
    {
        var (background, foreground) = state switch
        {
            ExecutionState.WaitingForTarget => ("#FFF1CC", "#946000"),
            ExecutionState.Paused => ("#ECE8FF", "#5D47A8"),
            ExecutionState.Failed => ("#FFE1DE", "#A63732"),
            ExecutionState.Completed => ("#DDF5E8", "#287A4B"),
            _ => ("#DCEEFE", "#1769A6")
        };

        StateBadge.Background = (Brush)new BrushConverter().ConvertFromString(background)!;
        StateText.Foreground = (Brush)new BrushConverter().ConvertFromString(foreground)!;
    }

    private string Get(string key) => _localizationService.GetString(key);
}
