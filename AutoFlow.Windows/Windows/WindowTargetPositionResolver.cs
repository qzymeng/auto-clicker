using AutoFlow.Core.Automation.Models;
using AutoFlow.Core.Execution;
using AutoFlow.Core.Input;
using AutoFlow.Core.Windows;
using AutoFlow.Windows.Displays;

namespace AutoFlow.Windows.Windows;

public sealed class WindowTargetUnavailableException(string message)
    : ExecutionTargetUnavailableException(message);

public sealed class WindowTargetPositionResolver(
    IWindowCatalogService windowCatalogService,
    WindowTargetDefinition windowTarget,
    DisplayCoordinateAdaptation adaptation) : ITargetPositionResolver
{
    public ScreenPoint Resolve(TargetPosition target)
    {
        ArgumentNullException.ThrowIfNull(target);
        if (target.CoordinateSpace != CoordinateSpace.WindowClient)
        {
            throw new InvalidOperationException("目标坐标不是窗口客户区坐标。");
        }

        var match = WindowTargetMatcher.Match(
            windowTarget,
            windowCatalogService.GetVisibleWindows());
        if (match.Status != WindowTargetMatchStatus.Matched || match.Window is null)
        {
            throw new WindowTargetUnavailableException(
                match.Status == WindowTargetMatchStatus.Ambiguous
                    ? "窗口目标匹配到多个候选窗口。"
                    : "窗口目标当前不可用。");
        }

        var bounds = match.Window.ClientBounds;
        if (target.RecordedWidth <= 0 || target.RecordedHeight <= 0 ||
            bounds.Width <= 0 || bounds.Height <= 0)
        {
            throw new InvalidOperationException("录制或当前窗口客户区尺寸无效。");
        }

        var localX = adaptation == DisplayCoordinateAdaptation.Scale
            ? Scale(target.X, bounds.Width, target.RecordedWidth)
            : target.X;
        var localY = adaptation == DisplayCoordinateAdaptation.Scale
            ? Scale(target.Y, bounds.Height, target.RecordedHeight)
            : target.Y;
        return new ScreenPoint(
            checked(bounds.Left + localX),
            checked(bounds.Top + localY));
    }

    private static int Scale(int value, int currentSize, int recordedSize)
    {
        return checked((int)Math.Round(
            (double)value * currentSize / recordedSize,
            MidpointRounding.AwayFromZero));
    }
}
