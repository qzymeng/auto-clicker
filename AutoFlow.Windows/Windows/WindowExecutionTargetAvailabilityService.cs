using AutoFlow.Core.Automation.Models;
using AutoFlow.Core.Execution;
using AutoFlow.Core.Windows;
using AutoFlow.Core.Input;
using AutoFlow.Windows.Native;
using AutomationMouseAction = AutoFlow.Core.Automation.Models.MouseAction;

namespace AutoFlow.Windows.Windows;

public sealed class WindowExecutionTargetAvailabilityService(
    IWindowCatalogService windowCatalogService,
    ITargetPositionResolver? targetPositionResolver = null,
    Func<IntPtr>? foregroundWindowProvider = null) : IExecutionTargetAvailabilityService
{
    private readonly Func<IntPtr> _foregroundWindowProvider = foregroundWindowProvider
        ?? NativeMethods.GetForegroundWindow;

    public TargetAvailability Check(AutomationPreset preset, AutomationAction? action = null)
    {
        ArgumentNullException.ThrowIfNull(preset);
        if (preset.TargetMode == TargetMode.GlobalScreen)
        {
            return TargetAvailability.Available;
        }

        if (preset.WindowTarget is null)
        {
            return TargetAvailability.Unavailable("预设尚未配置目标窗口。");
        }

        var match = WindowTargetMatcher.Match(
            preset.WindowTarget,
            windowCatalogService.GetVisibleWindows());
        if (match.Status != WindowTargetMatchStatus.Matched || match.Window is null)
        {
            return match.Status == WindowTargetMatchStatus.Ambiguous
                ? TargetAvailability.Unavailable("匹配到多个目标窗口，正在等待唯一目标。")
                : TargetAvailability.Unavailable("未找到目标窗口，正在等待窗口出现。");
        }

        if (_foregroundWindowProvider() != match.Window.Handle)
        {
            return TargetAvailability.Unavailable("目标窗口不在前台，正在等待切换到目标窗口。");
        }

        try
        {
            return CheckMouseCoordinates(action, match.Window.ClientBounds);
        }
        catch (ExecutionTargetUnavailableException exception)
        {
            return TargetAvailability.Unavailable(exception.Message);
        }
    }

    private TargetAvailability CheckMouseCoordinates(
        AutomationAction? action,
        WindowClientBounds bounds)
    {
        if (action is not AutomationMouseAction mouse ||
            mouse.Operation == MouseOperation.Wheel ||
            targetPositionResolver is null)
        {
            return TargetAvailability.Available;
        }

        if (mouse.Target is not null &&
            RequiresTarget(mouse.Operation) &&
            !Contains(bounds, targetPositionResolver.Resolve(mouse.Target)))
        {
            return TargetAvailability.Unavailable("鼠标目标点不在目标窗口客户区内。");
        }

        if (mouse.Operation == MouseOperation.Drag &&
            mouse.EndTarget is not null &&
            !Contains(bounds, targetPositionResolver.Resolve(mouse.EndTarget)))
        {
            return TargetAvailability.Unavailable("拖拽终点不在目标窗口客户区内。");
        }

        return TargetAvailability.Available;
    }

    private static bool RequiresTarget(MouseOperation operation) => operation is
        MouseOperation.Move or MouseOperation.Click or MouseOperation.ButtonDown or
        MouseOperation.ButtonUp or MouseOperation.Drag;

    private static bool Contains(WindowClientBounds bounds, ScreenPoint point) =>
        point.X >= bounds.Left && point.X < bounds.Left + bounds.Width &&
        point.Y >= bounds.Top && point.Y < bounds.Top + bounds.Height;
}
