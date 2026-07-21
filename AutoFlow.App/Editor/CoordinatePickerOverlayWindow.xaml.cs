using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Controls;
using System.Windows.Media;
using System.Diagnostics;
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
    private readonly CoordinatePickerConstraint? _constraint;
    private readonly Func<int, int, string?>? _windowLabelProvider;
    private readonly string _currentWindowFormat;
    private readonly string _noWindowText;
    private readonly string _targetRegionFormat;
    private readonly string _outsideTargetFormat;
    private long _lastWindowLookupTimestamp;

    public CoordinatePickerOverlayWindow(
        DisplayMonitorSnapshot monitor,
        NativeWindowBoundsService windowBoundsService,
        string prompt,
        string monitorText,
        CoordinatePickerConstraint? constraint = null,
        Func<int, int, string?>? windowLabelProvider = null,
        string currentWindowFormat = "{0}",
        string noWindowText = "",
        string targetRegionFormat = "{0}",
        string outsideTargetFormat = "{0}")
    {
        _monitor = monitor ?? throw new ArgumentNullException(nameof(monitor));
        _windowBoundsService = windowBoundsService
            ?? throw new ArgumentNullException(nameof(windowBoundsService));
        _constraint = constraint;
        _windowLabelProvider = windowLabelProvider;
        _currentWindowFormat = currentWindowFormat;
        _noWindowText = noWindowText;
        _targetRegionFormat = targetRegionFormat;
        _outsideTargetFormat = outsideTargetFormat;

        InitializeComponent();
        PromptTextBlock.Text = prompt;
        MonitorTextBlock.Text = monitorText;
        SourceInitialized += OnSourceInitialized;
        Loaded += OnLoaded;
    }

    public event EventHandler<CoordinatePickedEventArgs>? PositionPicked;

    public event EventHandler? PickingCancelled;

    public bool ContainsScreenPosition(int screenX, int screenY) =>
        _monitor.Contains(screenX, screenY);

    public bool TryPickScreenPosition(int screenX, int screenY)
    {
        if (_constraint is not null && !_constraint.Contains(screenX, screenY))
        {
            UpdateConstraintState(screenX, screenY);
            return false;
        }

        var localX = Math.Clamp(screenX - _monitor.Left, 0, _monitor.Width - 1);
        var localY = Math.Clamp(screenY - _monitor.Top, 0, _monitor.Height - 1);
        var position = _monitor.CreateTargetPosition(_monitor.Left + localX, _monitor.Top + localY);
        PositionPicked?.Invoke(this, new CoordinatePickedEventArgs(position));
        return true;
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        var handle = new WindowInteropHelper(this).Handle;
        _windowBoundsService.SetBounds(handle, _monitor);
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        ShowConstraintRegion();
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

        var screenPoint = PointToScreen(position);
        var screenX = (int)Math.Round(screenPoint.X);
        var screenY = (int)Math.Round(screenPoint.Y);
        UpdateConstraintState(screenX, screenY);
        UpdateWindowLabel(screenX, screenY);
    }

    private void OnPreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        var screenPoint = PointToScreen(e.GetPosition(this));
        var screenX = (int)Math.Round(screenPoint.X);
        var screenY = (int)Math.Round(screenPoint.Y);
        TryPickScreenPosition(screenX, screenY);
        e.Handled = true;
    }

    private void ShowConstraintRegion()
    {
        if (_constraint is null)
        {
            ConstraintTextBlock.Visibility = Visibility.Collapsed;
            return;
        }

        ConstraintTextBlock.Text = string.Format(
            System.Globalization.CultureInfo.CurrentCulture,
            _targetRegionFormat,
            _constraint.Label);
        var topLeft = PointFromScreen(new Point(_constraint.Left, _constraint.Top));
        var bottomRight = PointFromScreen(new Point(
            _constraint.Left + _constraint.Width,
            _constraint.Top + _constraint.Height));
        Canvas.SetLeft(AllowedRegionBorder, topLeft.X);
        Canvas.SetTop(AllowedRegionBorder, topLeft.Y);
        AllowedRegionBorder.Width = Math.Max(0, bottomRight.X - topLeft.X);
        AllowedRegionBorder.Height = Math.Max(0, bottomRight.Y - topLeft.Y);
        AllowedRegionBorder.Visibility = Visibility.Visible;
    }

    private void UpdateConstraintState(int screenX, int screenY)
    {
        var isOutside = _constraint is not null && !_constraint.Contains(screenX, screenY);
        Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(
            isOutside ? "#38D93025" : "#260067C0"));
        var accent = new SolidColorBrush((Color)ColorConverter.ConvertFromString(
            isOutside ? "#FFD93025" : "#FF0067C0"));
        VerticalCrosshair.Stroke = accent;
        HorizontalCrosshair.Stroke = accent;

        if (_constraint is not null)
        {
            ConstraintTextBlock.Text = isOutside
                ? string.Format(
                    System.Globalization.CultureInfo.CurrentCulture,
                    _outsideTargetFormat,
                    _constraint.Label)
                : string.Format(
                    System.Globalization.CultureInfo.CurrentCulture,
                    _targetRegionFormat,
                    _constraint.Label);
            ConstraintTextBlock.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(
                isOutside ? "#FFD93025" : "#FF008A58"));
        }
    }

    private void UpdateWindowLabel(int screenX, int screenY)
    {
        if (_windowLabelProvider is null ||
            Stopwatch.GetElapsedTime(_lastWindowLookupTimestamp).TotalMilliseconds < 100)
        {
            return;
        }

        _lastWindowLookupTimestamp = Stopwatch.GetTimestamp();
        CurrentWindowTextBlock.Text = _windowLabelProvider(screenX, screenY) is { } label
            ? string.Format(
                System.Globalization.CultureInfo.CurrentCulture,
                _currentWindowFormat,
                label)
            : _noWindowText;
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
