using AutoFlow.Core.Automation.Models;
using AutoFlow.Core.Displays;
using AutoFlow.Core.Recording;
using AutoFlow.Core.Windows;

namespace AutoFlow.Tests;

[TestClass]
public sealed class RecordingTargetCoordinateTransformerTests
{
    private static readonly DisplayMonitorSnapshot Monitor = new(
        @"\\.\DISPLAY2",
        -1920,
        0,
        1920,
        1080,
        96,
        96);

    [TestMethod]
    public void ConvertToWindowClient_WithPointInsideTarget_UsesClientCoordinates()
    {
        var mouse = new MouseAction
        {
            Name = "点击",
            Operation = MouseOperation.Click,
            Target = Monitor.CreateTargetPosition(-1500, 300)
        };

        RecordingTargetCoordinateTransformer.ConvertToWindowClient(
            [mouse],
            new WindowClientBounds(-1600, 200, 800, 600),
            [Monitor]);

        Assert.AreEqual(CoordinateSpace.WindowClient, mouse.Target.CoordinateSpace);
        Assert.AreEqual(100, mouse.Target.X);
        Assert.AreEqual(100, mouse.Target.Y);
        Assert.AreEqual(800, mouse.Target.RecordedWidth);
        Assert.AreEqual(string.Empty, mouse.Target.MonitorDeviceName);
    }

    [TestMethod]
    public void ConvertToWindowClient_WithPointOutsideTarget_LeavesMonitorCoordinateForValidation()
    {
        var mouse = new MouseAction
        {
            Name = "点击",
            Operation = MouseOperation.Click,
            Target = Monitor.CreateTargetPosition(-1800, 50)
        };

        RecordingTargetCoordinateTransformer.ConvertToWindowClient(
            [mouse],
            new WindowClientBounds(-1600, 200, 800, 600),
            [Monitor]);

        Assert.AreEqual(CoordinateSpace.Monitor, mouse.Target.CoordinateSpace);
        Assert.AreEqual(@"\\.\DISPLAY2", mouse.Target.MonitorDeviceName);
    }

    [TestMethod]
    public void ConvertToWindowClient_WheelDoesNotRequireClientCoordinate()
    {
        var wheel = new MouseAction
        {
            Name = "滚轮",
            Operation = MouseOperation.Wheel,
            WheelDelta = 120,
            Target = Monitor.CreateTargetPosition(-1800, 50)
        };

        RecordingTargetCoordinateTransformer.ConvertToWindowClient(
            [wheel],
            new WindowClientBounds(-1600, 200, 800, 600),
            [Monitor]);
        var filtered = RecordingTargetCoordinateTransformer.RemoveUnconvertibleWindowActions(
            [wheel]);

        Assert.HasCount(1, filtered);
        Assert.AreEqual(CoordinateSpace.Monitor, wheel.Target.CoordinateSpace);
    }

    [TestMethod]
    public void RemoveUnconvertibleWindowActions_RemovesOutsideMoveButKeepsWheel()
    {
        var move = new MouseAction
        {
            Name = "移动",
            Operation = MouseOperation.Move,
            Target = Monitor.CreateTargetPosition(-1800, 50)
        };
        var wheel = new MouseAction
        {
            Name = "滚轮",
            Operation = MouseOperation.Wheel,
            WheelDelta = 120,
            Target = Monitor.CreateTargetPosition(-1800, 50)
        };

        var filtered = RecordingTargetCoordinateTransformer.RemoveUnconvertibleWindowActions(
            [move, wheel]);

        Assert.HasCount(1, filtered);
        Assert.AreSame(wheel, filtered[0]);
    }
}
