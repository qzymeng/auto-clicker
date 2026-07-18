using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using AutoFlow.Core.Automation.Models;
using AutoFlow.Core.Displays;
using AutoFlow.Windows.Displays;

namespace AutoFlow.App.Editor;

public sealed class CoordinatePickedEventArgs(TargetPosition position) : EventArgs
{
    public TargetPosition Position { get; } = position;
}

public partial class CoordinatePickerOverlayWindow : Window
{
    private readonly DisplayMonitorSnapshot _monitor;
    private readonly NativeWindowBoundsService _windowBoundsService;

    public CoordinatePickerOverlayWindow(
        DisplayMonitorSnapshot monitor,
        NativeWindowBoundsService windowBoundsService,
        string prompt,
        string monitorText)
    {
        _monitor = monitor ?? throw new ArgumentNullException(nameof(monitor));
        _windowBoundsService = windowBoundsService
            ?? throw new ArgumentNullException(nameof(windowBoundsService));

        InitializeComponent();
        PromptTextBlock.Text = prompt;
        MonitorTextBlock.Text = monitorText;
        SourceInitialized += OnSourceInitialized;
        Loaded += OnLoaded;
    }

    public event EventHandler<CoordinatePickedEventArgs>? PositionPicked;

    public event EventHandler? PickingCancelled;

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        var handle = new WindowInteropHelper(this).Handle;
        _windowBoundsService.SetBounds(handle, _monitor);
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        Activate();
        Keyboard.Focus(this);
    }

    private void OnMouseMove(object sender, MouseEventArgs e)
    {
        var position = e.GetPosition(OverlayRoot);
        VerticalCrosshair.X1 = position.X;
        VerticalCrosshair.X2 = position.X;
        HorizontalCrosshair.Y1 = position.Y;
        HorizontalCrosshair.Y2 = position.Y;
    }

    private void OnPreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        var screenPoint = PointToScreen(e.GetPosition(this));
        var localX = Math.Clamp(
            (int)Math.Round(screenPoint.X) - _monitor.Left,
            0,
            _monitor.Width - 1);
        var localY = Math.Clamp(
            (int)Math.Round(screenPoint.Y) - _monitor.Top,
            0,
            _monitor.Height - 1);
        var position = _monitor.CreateTargetPosition(
            _monitor.Left + localX,
            _monitor.Top + localY);
        PositionPicked?.Invoke(this, new CoordinatePickedEventArgs(position));
        e.Handled = true;
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape)
        {
            return;
        }

        PickingCancelled?.Invoke(this, EventArgs.Empty);
        e.Handled = true;
    }
}
