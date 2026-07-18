using System.Windows;
using AutoFlow.Core.Automation.Models;
using AutoFlow.Core.Execution;
using AutoFlow.Core.Input;

namespace AutoFlow.App.Diagnostics;

internal sealed class ControlTargetPositionResolver(
    IReadOnlyDictionary<string, FrameworkElement> targets) : ITargetPositionResolver
{
    public ScreenPoint Resolve(TargetPosition target)
    {
        if (!targets.TryGetValue(target.MonitorDeviceName, out var element))
        {
            throw new InvalidOperationException($"找不到诊断目标：{target.MonitorDeviceName}。");
        }

        return element.Dispatcher.Invoke(() =>
        {
            var center = element.PointToScreen(
                new Point(element.ActualWidth / 2, element.ActualHeight / 2));
            return new ScreenPoint(
                Convert.ToInt32(Math.Round(center.X)),
                Convert.ToInt32(Math.Round(center.Y)));
        });
    }
}
