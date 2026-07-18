using AutoFlow.Core.Automation.Models;
using AutoFlow.Core.Displays;
using AutoFlow.Core.Windows;

namespace AutoFlow.App.Editor;

internal sealed class PresetCoordinatePickerService(
    ICoordinatePickerService inner,
    AutomationPreset preset,
    IDisplayMonitorService displayMonitorService,
    IWindowCatalogService windowCatalogService) : ICoordinatePickerService
{
    public async Task<TargetPosition?> PickAsync(
        string prompt,
        CancellationToken cancellationToken = default,
        CoordinatePickerConstraint? constraint = null,
        bool showWindowLabel = false)
    {
        if (preset.TargetMode != TargetMode.WindowBound)
        {
            return await inner.PickAsync(
                prompt,
                cancellationToken,
                constraint,
                showWindowLabel);
        }

        if (preset.WindowTarget is null)
        {
            throw new InvalidOperationException("请先选择要绑定的目标窗口。");
        }

        var match = WindowTargetMatcher.Match(
            preset.WindowTarget,
            windowCatalogService.GetVisibleWindows());
        if (match.Status != WindowTargetMatchStatus.Matched || match.Window is null)
        {
            throw new InvalidOperationException(
                match.Status == WindowTargetMatchStatus.Ambiguous
                    ? "目标窗口匹配不唯一，请调整标题特征。"
                    : "目标窗口当前不可用。");
        }

        var bounds = match.Window.ClientBounds;
        var targetConstraint = new CoordinatePickerConstraint(
            bounds.Left,
            bounds.Top,
            bounds.Width,
            bounds.Height,
            string.IsNullOrWhiteSpace(match.Window.Title)
                ? match.Window.ProcessName
                : match.Window.Title);
        var position = await inner.PickAsync(
            prompt,
            cancellationToken,
            targetConstraint,
            showWindowLabel: false);
        if (position is null)
        {
            return null;
        }

        var monitor = displayMonitorService.GetMonitors().FirstOrDefault(candidate =>
            string.Equals(
                candidate.DeviceName,
                position.MonitorDeviceName,
                StringComparison.OrdinalIgnoreCase)) ??
            throw new InvalidOperationException("点选位置所在的显示器已不可用。");
        var screenX = checked(monitor.Left + position.X);
        var screenY = checked(monitor.Top + position.Y);
        var localX = screenX - bounds.Left;
        var localY = screenY - bounds.Top;
        if (localX < 0 || localX >= bounds.Width || localY < 0 || localY >= bounds.Height)
        {
            throw new InvalidOperationException("请选择目标窗口客户区内的位置。");
        }

        return new TargetPosition
        {
            CoordinateSpace = CoordinateSpace.WindowClient,
            X = localX,
            Y = localY,
            RecordedWidth = bounds.Width,
            RecordedHeight = bounds.Height,
            DpiX = position.DpiX,
            DpiY = position.DpiY
        };
    }
}
