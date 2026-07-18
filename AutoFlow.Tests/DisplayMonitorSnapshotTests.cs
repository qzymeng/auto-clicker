using AutoFlow.Core.Displays;

namespace AutoFlow.Tests;

[TestClass]
public sealed class DisplayMonitorSnapshotTests
{
    [TestMethod]
    public void CreateTargetPosition_WithNegativeMonitorOrigin_UsesMonitorLocalPixels()
    {
        var monitor = new DisplayMonitorSnapshot(
            "DISPLAY2",
            Left: -1920,
            Top: 0,
            Width: 1920,
            Height: 1080,
            DpiX: 144,
            DpiY: 144);

        var target = monitor.CreateTargetPosition(screenX: -100, screenY: 240);

        Assert.AreEqual("DISPLAY2", target.MonitorDeviceName);
        Assert.AreEqual(1820, target.X);
        Assert.AreEqual(240, target.Y);
        Assert.AreEqual(1920, target.RecordedWidth);
        Assert.AreEqual(1080, target.RecordedHeight);
        Assert.AreEqual((uint)144, target.DpiX);
        Assert.AreEqual((uint)144, target.DpiY);
    }

    [TestMethod]
    public void CreateTargetPosition_OutsideMonitor_Throws()
    {
        var monitor = new DisplayMonitorSnapshot(
            "DISPLAY1",
            Left: 0,
            Top: 0,
            Width: 1920,
            Height: 1080,
            DpiX: 96,
            DpiY: 96);

        Assert.ThrowsExactly<ArgumentOutOfRangeException>(
            () => monitor.CreateTargetPosition(screenX: 1920, screenY: 100));
    }
}
