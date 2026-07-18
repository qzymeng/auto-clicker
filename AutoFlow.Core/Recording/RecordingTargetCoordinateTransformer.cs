using AutoFlow.Core.Automation.Models;
using AutoFlow.Core.Displays;
using AutoFlow.Core.Windows;
using AutomationMouseAction = AutoFlow.Core.Automation.Models.MouseAction;

namespace AutoFlow.Core.Recording;

public static class RecordingTargetCoordinateTransformer
{
    public static void ConvertToWindowClient(
        IReadOnlyList<AutomationAction> actions,
        WindowClientBounds bounds,
        IReadOnlyList<DisplayMonitorSnapshot> monitors)
    {
        ArgumentNullException.ThrowIfNull(actions);
        ArgumentNullException.ThrowIfNull(bounds);
        ArgumentNullException.ThrowIfNull(monitors);

        foreach (var action in actions.OfType<AutomationMouseAction>())
        {
            if (!RequiresWindowClientCoordinate(action))
            {
                continue;
            }

            ConvertTarget(action.Target, bounds, monitors);
            ConvertTarget(action.EndTarget, bounds, monitors);
        }
    }

    public static IReadOnlyList<AutomationAction> RemoveUnconvertibleWindowActions(
        IReadOnlyList<AutomationAction> actions)
    {
        ArgumentNullException.ThrowIfNull(actions);
        return actions.Where(action =>
            action is not AutomationMouseAction mouse ||
            !RequiresWindowClientCoordinate(mouse) ||
            mouse.Target?.CoordinateSpace == CoordinateSpace.WindowClient &&
            (mouse.Operation != MouseOperation.Drag ||
             mouse.EndTarget?.CoordinateSpace == CoordinateSpace.WindowClient))
            .ToArray();
    }

    public static bool RequiresWindowClientCoordinate(AutomationMouseAction mouse)
    {
        ArgumentNullException.ThrowIfNull(mouse);
        var isPositionSensitiveButtonOperation = mouse.Operation is
            MouseOperation.Click or MouseOperation.ButtonDown or MouseOperation.ButtonUp;
        var isLeftOrRightButton = mouse.Button is
            AutoFlow.Core.Input.AutomationMouseButton.Left or
            AutoFlow.Core.Input.AutomationMouseButton.Right;
        return mouse.Operation is MouseOperation.Move or MouseOperation.Drag ||
            isPositionSensitiveButtonOperation && isLeftOrRightButton;
    }

    private static void ConvertTarget(
        TargetPosition? target,
        WindowClientBounds bounds,
        IReadOnlyList<DisplayMonitorSnapshot> monitors)
    {
        if (target is null)
        {
            return;
        }

        var monitor = monitors.FirstOrDefault(candidate => string.Equals(
            candidate.DeviceName,
            target.MonitorDeviceName,
            StringComparison.OrdinalIgnoreCase)) ??
            throw new InvalidOperationException("录制动作所在的显示器不可用。");
        var screenX = checked(monitor.Left + target.X);
        var screenY = checked(monitor.Top + target.Y);
        if (!Contains(bounds, screenX, screenY))
        {
            return;
        }

        target.CoordinateSpace = CoordinateSpace.WindowClient;
        target.MonitorDeviceName = string.Empty;
        target.X = screenX - bounds.Left;
        target.Y = screenY - bounds.Top;
        target.RecordedWidth = bounds.Width;
        target.RecordedHeight = bounds.Height;
    }

    private static bool Contains(WindowClientBounds bounds, int screenX, int screenY) =>
        screenX >= bounds.Left && screenX < bounds.Left + bounds.Width &&
        screenY >= bounds.Top && screenY < bounds.Top + bounds.Height;
}
