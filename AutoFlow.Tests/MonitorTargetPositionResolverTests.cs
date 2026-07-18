using AutoFlow.Core.Automation.Models;
using AutoFlow.Core.Displays;
using AutoFlow.Windows.Displays;

namespace AutoFlow.Tests;

[TestClass]
public sealed class MonitorTargetPositionResolverTests
{
    private static readonly DisplayMonitorSnapshot LeftMonitor = new(
        @"\\.\DISPLAY2",
        -1920,
        0,
        1920,
        1080,
        96,
        96);

    [TestMethod]
    public void Resolve_WithNegativeMonitorOrigin_UsesMonitorLocalPixels()
    {
        var resolver = new MonitorTargetPositionResolver(
            new FixedDisplayMonitorService(LeftMonitor),
            DisplayCoordinateAdaptation.OriginalPixels);

        var point = resolver.Resolve(CreateTarget(100, 200, 1920, 1080));

        Assert.AreEqual(-1820, point.X);
        Assert.AreEqual(200, point.Y);
    }

    [TestMethod]
    public void Resolve_WithScale_MapsRecordedResolutionToCurrentResolution()
    {
        var current = LeftMonitor with { Left = 300, Width = 2560, Height = 1440 };
        var resolver = new MonitorTargetPositionResolver(
            new FixedDisplayMonitorService(current),
            DisplayCoordinateAdaptation.Scale);

        var point = resolver.Resolve(CreateTarget(960, 540, 1920, 1080));

        Assert.AreEqual(1580, point.X);
        Assert.AreEqual(720, point.Y);
    }

    [TestMethod]
    public void Resolve_WhenMonitorIsMissing_ThrowsWithoutFallback()
    {
        var resolver = new MonitorTargetPositionResolver(
            new FixedDisplayMonitorService(LeftMonitor),
            DisplayCoordinateAdaptation.OriginalPixels);
        var target = CreateTarget(10, 10, 1920, 1080);
        target.MonitorDeviceName = @"\\.\DISPLAY9";

        Assert.Throws<InvalidOperationException>(() => resolver.Resolve(target));
    }

    private static TargetPosition CreateTarget(int x, int y, int width, int height) => new()
    {
        CoordinateSpace = CoordinateSpace.Monitor,
        MonitorDeviceName = @"\\.\DISPLAY2",
        X = x,
        Y = y,
        RecordedWidth = width,
        RecordedHeight = height,
        DpiX = 96,
        DpiY = 96
    };

    private sealed class FixedDisplayMonitorService(params DisplayMonitorSnapshot[] monitors)
        : IDisplayMonitorService
    {
        public IReadOnlyList<DisplayMonitorSnapshot> GetMonitors() => monitors;
    }
}
