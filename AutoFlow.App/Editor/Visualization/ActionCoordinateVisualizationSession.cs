using AutoFlow.Core.Automation.Models;
using AutoFlow.Core.Displays;
using AutoFlow.Core.Windows;
using AutomationMouseAction = AutoFlow.Core.Automation.Models.MouseAction;

namespace AutoFlow.App.Editor.Visualization;

public enum VisualizationMarkerKind
{
    Target,
    End
}

public readonly record struct ScreenPoint(int X, int Y);

public sealed class ActionCoordinateVisualizationSession
{
    private readonly AutomationMouseAction _action;
    private readonly TargetMode _targetMode;
    private readonly IReadOnlyList<DisplayMonitorSnapshot> _monitors;
    private readonly WindowClientBounds? _clientBounds;

    public ActionCoordinateVisualizationSession(
        AutomationMouseAction action,
        TargetMode targetMode,
        IReadOnlyList<DisplayMonitorSnapshot> monitors,
        WindowClientBounds? clientBounds = null)
    {
        _action = action ?? throw new ArgumentNullException(nameof(action));
        _targetMode = targetMode;
        _monitors = monitors ?? throw new ArgumentNullException(nameof(monitors));
        _clientBounds = clientBounds;

        if (_monitors.Count == 0)
        {
            throw new InvalidOperationException("No display monitor is available.");
        }

        if (targetMode == TargetMode.WindowBound && clientBounds is null)
        {
            throw new InvalidOperationException("The bound window client area is unavailable.");
        }

        TargetPoint = Resolve(action.Target, nameof(action.Target));
        EndPoint = action.Operation == MouseOperation.Drag
            ? Resolve(action.EndTarget, nameof(action.EndTarget))
            : null;
    }

    public event EventHandler? Changed;

    public ScreenPoint TargetPoint { get; private set; }

    public ScreenPoint? EndPoint { get; private set; }

    public WindowClientBounds? ClientBounds => _clientBounds;

    public void MoveMarker(VisualizationMarkerKind marker, int screenX, int screenY)
    {
        var point = Constrain(new ScreenPoint(screenX, screenY));
        if (marker == VisualizationMarkerKind.End)
        {
            if (EndPoint is null)
            {
                throw new InvalidOperationException("This action has no drag endpoint.");
            }

            EndPoint = point;
        }
        else
        {
            TargetPoint = point;
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void Apply()
    {
        _action.Target = CreatePosition(TargetPoint);
        if (EndPoint is { } endPoint)
        {
            _action.EndTarget = CreatePosition(endPoint);
        }
    }

    private ScreenPoint Resolve(TargetPosition? position, string parameterName)
    {
        if (position is null)
        {
            throw new InvalidOperationException($"{parameterName} is missing.");
        }

        if (_targetMode == TargetMode.WindowBound)
        {
            var bounds = _clientBounds!;
            return Constrain(new ScreenPoint(bounds.Left + position.X, bounds.Top + position.Y));
        }

        var monitor = _monitors.FirstOrDefault(candidate =>
            string.Equals(candidate.DeviceName, position.MonitorDeviceName, StringComparison.OrdinalIgnoreCase));

        // 名称不匹配时，尝试通过坐标推断：计算屏幕点是否落在某显示器范围内
        if (monitor is null)
        {
            monitor = _monitors.FirstOrDefault(candidate =>
            {
                var screenX = candidate.Left + position.X;
                var screenY = candidate.Top + position.Y;
                return _monitors.Any(m => m.Contains(screenX, screenY));
            });
        }

        if (monitor is null)
        {
            throw new InvalidOperationException(
                $"显示器 '{position.MonitorDeviceName}' 已不可用，请重新选择位置。");
        }

        return new ScreenPoint(monitor.Left + position.X, monitor.Top + position.Y);
    }

    private ScreenPoint Constrain(ScreenPoint point)
    {
        if (_clientBounds is not { } bounds)
        {
            return point;
        }

        return new ScreenPoint(
            Math.Clamp(point.X, bounds.Left, bounds.Left + bounds.Width - 1),
            Math.Clamp(point.Y, bounds.Top, bounds.Top + bounds.Height - 1));
    }

    private TargetPosition CreatePosition(ScreenPoint point)
    {
        if (_targetMode == TargetMode.WindowBound)
        {
            var bounds = _clientBounds!;
            var monitor = FindMonitor(point);
            return new TargetPosition
            {
                CoordinateSpace = CoordinateSpace.WindowClient,
                X = point.X - bounds.Left,
                Y = point.Y - bounds.Top,
                RecordedWidth = bounds.Width,
                RecordedHeight = bounds.Height,
                DpiX = monitor.DpiX,
                DpiY = monitor.DpiY
            };
        }

        return FindMonitor(point).CreateTargetPosition(point.X, point.Y);
    }

    private DisplayMonitorSnapshot FindMonitor(ScreenPoint point)
    {
        return _monitors.FirstOrDefault(monitor => monitor.Contains(point.X, point.Y))
            ?? throw new InvalidOperationException("The selected position is outside every display monitor.");
    }
}
