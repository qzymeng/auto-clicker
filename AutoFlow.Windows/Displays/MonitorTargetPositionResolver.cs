using AutoFlow.Core.Automation.Models;
using AutoFlow.Core.Displays;
using AutoFlow.Core.Execution;
using AutoFlow.Core.Input;

namespace AutoFlow.Windows.Displays;

public enum DisplayCoordinateAdaptation
{
    OriginalPixels,
    Scale
}

public sealed class MonitorTargetPositionResolver(
    IDisplayMonitorService displayMonitorService,
    DisplayCoordinateAdaptation adaptation) : ITargetPositionResolver
{
    public ScreenPoint Resolve(TargetPosition target)
    {
        ArgumentNullException.ThrowIfNull(target);

        if (target.CoordinateSpace != CoordinateSpace.Monitor)
        {
            throw new InvalidOperationException("目标坐标不是显示器坐标，无法按显示器解析。");
        }

        var monitor = displayMonitorService.GetMonitors().FirstOrDefault(
            candidate => string.Equals(
                candidate.DeviceName,
                target.MonitorDeviceName,
                StringComparison.OrdinalIgnoreCase)) ??
            throw new InvalidOperationException($"找不到录制时的显示器：{target.MonitorDeviceName}。");

        if (target.RecordedWidth <= 0 || target.RecordedHeight <= 0 ||
            monitor.Width <= 0 || monitor.Height <= 0)
        {
            throw new InvalidOperationException("录制或当前显示器尺寸无效。");
        }

        var localX = adaptation == DisplayCoordinateAdaptation.Scale
            ? Scale(target.X, monitor.Width, target.RecordedWidth)
            : target.X;
        var localY = adaptation == DisplayCoordinateAdaptation.Scale
            ? Scale(target.Y, monitor.Height, target.RecordedHeight)
            : target.Y;

        return new ScreenPoint(checked(monitor.Left + localX), checked(monitor.Top + localY));
    }

    private static int Scale(int value, int currentSize, int recordedSize)
    {
        return checked((int)Math.Round(
            (double)value * currentSize / recordedSize,
            MidpointRounding.AwayFromZero));
    }
}
