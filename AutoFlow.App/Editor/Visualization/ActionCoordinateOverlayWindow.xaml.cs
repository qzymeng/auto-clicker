using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using AutoFlow.Core.Displays;
using AutoFlow.Windows.Displays;

namespace AutoFlow.App.Editor.Visualization;

public partial class ActionCoordinateOverlayWindow : Window
{
    private const double MarkerRadius = 20;
    private readonly DisplayMonitorSnapshot _monitor;
    private readonly ActionCoordinateVisualizationSession _session;
    private readonly NativeWindowBoundsService _windowBoundsService;
    private VisualizationMarkerKind? _draggedMarker;

    public ActionCoordinateOverlayWindow(
        DisplayMonitorSnapshot monitor,
        ActionCoordinateVisualizationSession session,
        NativeWindowBoundsService windowBoundsService,
        bool showsToolbar,
        string heading,
        string hint,
        string applyText,
        string cancelText)
    {
        _monitor = monitor ?? throw new ArgumentNullException(nameof(monitor));
        _session = session ?? throw new ArgumentNullException(nameof(session));
        _windowBoundsService = windowBoundsService
            ?? throw new ArgumentNullException(nameof(windowBoundsService));

        InitializeComponent();
        Toolbar.Visibility = showsToolbar ? Visibility.Visible : Visibility.Collapsed;
        HeadingText.Text = heading;
        HintText.Text = hint;
        ApplyButton.Content = applyText;
        CancelButton.Content = cancelText;
        SourceInitialized += OnSourceInitialized;
        Loaded += OnLoaded;
        SizeChanged += (_, _) => RenderSession();
        _session.Changed += OnSessionChanged;
    }

    public event EventHandler? ApplyRequested;

    public event EventHandler? CancelRequested;

    protected override void OnClosed(EventArgs e)
    {
        _session.Changed -= OnSessionChanged;
        base.OnClosed(e);
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        _windowBoundsService.SetBounds(new WindowInteropHelper(this).Handle, _monitor);
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        RenderSession();
        if (Toolbar.Visibility == Visibility.Visible)
        {
            Activate();
            Keyboard.Focus(this);
        }
    }

    private void OnSessionChanged(object? sender, EventArgs e) => RenderSession();

    private void RenderSession()
    {
        if (ActualWidth <= 0 || ActualHeight <= 0)
        {
            return;
        }

        RenderClientBounds();
        PlaceMarker(TargetMarker, TargetLabel, _session.TargetPoint);

        if (_session.EndPoint is { } endPoint)
        {
            EndMarker.Visibility = Visibility.Visible;
            EndLabel.Visibility = Visibility.Visible;
            PlaceMarker(EndMarker, EndLabel, endPoint);
            RenderArrow(_session.TargetPoint, endPoint);
        }
        else
        {
            EndMarker.Visibility = Visibility.Collapsed;
            EndLabel.Visibility = Visibility.Collapsed;
            ArrowLine.Visibility = Visibility.Collapsed;
            ArrowHeadShape.Visibility = Visibility.Collapsed;
        }
    }

    private void RenderClientBounds()
    {
        if (_session.ClientBounds is not { } bounds)
        {
            ClientRegionBorder.Visibility = Visibility.Collapsed;
            return;
        }

        var topLeft = ToLocal(new ScreenPoint(bounds.Left, bounds.Top));
        var bottomRight = ToLocal(new ScreenPoint(
            bounds.Left + bounds.Width,
            bounds.Top + bounds.Height));
        Canvas.SetLeft(ClientRegionBorder, topLeft.X);
        Canvas.SetTop(ClientRegionBorder, topLeft.Y);
        ClientRegionBorder.Width = Math.Max(0, bottomRight.X - topLeft.X);
        ClientRegionBorder.Height = Math.Max(0, bottomRight.Y - topLeft.Y);
        ClientRegionBorder.Visibility = Visibility.Visible;
    }

    private void PlaceMarker(FrameworkElement marker, FrameworkElement label, ScreenPoint point)
    {
        var isOnMonitor = _monitor.Contains(point.X, point.Y);
        marker.Visibility = isOnMonitor ? Visibility.Visible : Visibility.Collapsed;
        label.Visibility = isOnMonitor ? Visibility.Visible : Visibility.Collapsed;
        if (!isOnMonitor)
        {
            return;
        }

        var local = ToLocal(point);
        Canvas.SetLeft(marker, local.X - marker.Width / 2);
        Canvas.SetTop(marker, local.Y - marker.Height / 2);
        Canvas.SetLeft(label, local.X - 4);
        Canvas.SetTop(label, local.Y - 8);
    }

    private void RenderArrow(ScreenPoint start, ScreenPoint end)
    {
        var localStart = ToLocal(start);
        var localEnd = ToLocal(end);
        ArrowLine.X1 = localStart.X;
        ArrowLine.Y1 = localStart.Y;
        ArrowLine.X2 = localEnd.X;
        ArrowLine.Y2 = localEnd.Y;
        ArrowLine.Visibility = Visibility.Visible;

        var arrow = ArrowGeometry.Create(start, end, 22);
        if (arrow is null || !_monitor.Contains(end.X, end.Y))
        {
            ArrowHeadShape.Visibility = Visibility.Collapsed;
            return;
        }

        ArrowHeadShape.Points = new PointCollection(
        [
            ToLocal(arrow.Tip),
            ToLocal(arrow.WingA),
            ToLocal(arrow.WingB)
        ]);
        ArrowHeadShape.Visibility = Visibility.Visible;
    }

    private Point ToLocal(ScreenPoint point) => new(
        (point.X - _monitor.Left) * ActualWidth / _monitor.Width,
        (point.Y - _monitor.Top) * ActualHeight / _monitor.Height);

    private ScreenPoint ToScreen(Point localPoint) => new(
        _monitor.Left + (int)Math.Round(localPoint.X * _monitor.Width / ActualWidth),
        _monitor.Top + (int)Math.Round(localPoint.Y * _monitor.Height / ActualHeight));

    private void OnPreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        var screenPoint = ToScreen(e.GetPosition(OverlayRoot));
        _draggedMarker = HitTestMarker(screenPoint);
        if (_draggedMarker is null)
        {
            return;
        }

        CaptureMouse();
        e.Handled = true;
    }

    private VisualizationMarkerKind? HitTestMarker(ScreenPoint point)
    {
        if (_session.EndPoint is { } end && Distance(point, end) <= MarkerRadius)
        {
            return VisualizationMarkerKind.End;
        }

        return Distance(point, _session.TargetPoint) <= MarkerRadius
            ? VisualizationMarkerKind.Target
            : null;
    }

    private static double Distance(ScreenPoint left, ScreenPoint right)
    {
        var x = left.X - right.X;
        var y = left.Y - right.Y;
        return Math.Sqrt((double)x * x + (double)y * y);
    }

    private void OnMouseMove(object sender, MouseEventArgs e)
    {
        if (_draggedMarker is not { } marker || e.LeftButton != MouseButtonState.Pressed)
        {
            return;
        }

        var screen = PointToScreen(e.GetPosition(this));
        _session.MoveMarker(
            marker,
            (int)Math.Round(screen.X),
            (int)Math.Round(screen.Y));
    }

    private void OnPreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (_draggedMarker is null)
        {
            return;
        }

        _draggedMarker = null;
        ReleaseMouseCapture();
        e.Handled = true;
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            CancelRequested?.Invoke(this, EventArgs.Empty);
            e.Handled = true;
        }
    }

    private void OnApplyClick(object sender, RoutedEventArgs e) =>
        ApplyRequested?.Invoke(this, EventArgs.Empty);

    private void OnCancelClick(object sender, RoutedEventArgs e) =>
        CancelRequested?.Invoke(this, EventArgs.Empty);
}
