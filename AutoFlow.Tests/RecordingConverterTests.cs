using AutoFlow.Core.Automation.Models;
using AutoFlow.Core.Configuration;
using AutoFlow.Core.Displays;
using AutoFlow.Core.Input;
using AutoFlow.Core.Recording;
using AutomationMouseAction = AutoFlow.Core.Automation.Models.MouseAction;

namespace AutoFlow.Tests;

[TestClass]
public sealed class RecordingConverterTests
{
    private static readonly DisplayMonitorSnapshot PrimaryMonitor = new(
        "DISPLAY1",
        0,
        0,
        1920,
        1080,
        96,
        96);

    [TestMethod]
    public void Convert_FullTrajectory_SamplesMovesAndPreservesKeyboardOrder()
    {
        RawInputEvent[] events =
        [
            RawInputEvent.MouseMove(0, 10, 10),
            RawInputEvent.MouseMove(5, 15, 15),
            RawInputEvent.MouseMove(20, 20, 20),
            RawInputEvent.KeyDown(30, VirtualKey.LeftControl),
            RawInputEvent.KeyUp(40, VirtualKey.LeftControl)
        ];
        var converter = new RecordingConverter();

        var actions = converter.Convert(
            events,
            new RecordingOptions(RecordingMode.FullTrajectory, RecordingPrecision.Standard),
            [PrimaryMonitor]);

        Assert.HasCount(4, actions);
        Assert.AreEqual(MouseOperation.Move, ((AutomationMouseAction)actions[0]).Operation);
        Assert.AreEqual(20, ((AutomationMouseAction)actions[1]).Target?.X);
        Assert.AreEqual(KeyboardOperation.KeyDown, ((KeyboardAction)actions[2]).Operation);
        Assert.AreEqual(VirtualKey.LeftControl, ((KeyboardAction)actions[2]).Key);
        Assert.AreEqual(KeyboardOperation.KeyUp, ((KeyboardAction)actions[3]).Operation);
        Assert.IsTrue(actions.All(action => action.Source == ActionSource.Recording));
        AssertFixedWait(actions[1], 20);
        AssertFixedWait(actions[2], 10);
        AssertFixedWait(actions[3], 10);
    }

    [TestMethod]
    public void Convert_KeyPositions_CreatesClickAndDragOnNegativeMonitor()
    {
        var leftMonitor = new DisplayMonitorSnapshot(
            "DISPLAY-LEFT",
            -1280,
            0,
            1280,
            1024,
            120,
            120);
        RawInputEvent[] events =
        [
            RawInputEvent.MouseButtonDown(100, -1000, 100, AutomationMouseButton.Left),
            RawInputEvent.MouseButtonUp(130, -1000, 100, AutomationMouseButton.Left),
            RawInputEvent.MouseButtonDown(200, -900, 100, AutomationMouseButton.Left),
            RawInputEvent.MouseMove(250, -800, 200),
            RawInputEvent.MouseButtonUp(300, -800, 200, AutomationMouseButton.Left)
        ];
        var converter = new RecordingConverter();

        var actions = converter.Convert(
            events,
            new RecordingOptions(RecordingMode.KeyPositions, RecordingPrecision.High),
            [leftMonitor]);

        Assert.HasCount(2, actions);
        var click = (AutomationMouseAction)actions[0];
        Assert.AreEqual(MouseOperation.Click, click.Operation);
        Assert.AreEqual("DISPLAY-LEFT", click.Target?.MonitorDeviceName);
        Assert.AreEqual(280, click.Target?.X);
        Assert.AreEqual(100, click.Target?.Y);

        var drag = (AutomationMouseAction)actions[1];
        Assert.AreEqual(MouseOperation.Drag, drag.Operation);
        Assert.AreEqual(380, drag.Target?.X);
        Assert.AreEqual(480, drag.EndTarget?.X);
        Assert.AreEqual(100, drag.DragDurationMs);
        AssertFixedWait(drag, 70);
    }

    [TestMethod]
    public void Convert_KeyPositions_PreservesEveryConsecutiveClick()
    {
        RawInputEvent[] events =
        [
            RawInputEvent.MouseButtonDown(10, 300, 300, AutomationMouseButton.Left),
            RawInputEvent.MouseButtonUp(20, 300, 300, AutomationMouseButton.Left),
            RawInputEvent.MouseButtonDown(100, 300, 300, AutomationMouseButton.Left),
            RawInputEvent.MouseButtonUp(110, 300, 300, AutomationMouseButton.Left),
            RawInputEvent.MouseButtonDown(200, 300, 300, AutomationMouseButton.Left),
            RawInputEvent.MouseButtonUp(210, 300, 300, AutomationMouseButton.Left)
        ];
        var converter = new RecordingConverter();

        var actions = converter.Convert(
            events,
            new RecordingOptions(RecordingMode.KeyPositions, RecordingPrecision.Standard),
            [PrimaryMonitor]);

        Assert.HasCount(3, actions);
        Assert.IsTrue(actions.All(action =>
            action is AutomationMouseAction { Operation: MouseOperation.Click, ClickCount: 1 }));
    }

    [TestMethod]
    public void Convert_FiltersInjectedAndStopShortcutEvents()
    {
        RawInputEvent[] events =
        [
            RawInputEvent.KeyDown(0, VirtualKey.A, isInjected: true),
            RawInputEvent.KeyDown(10, VirtualKey.B, isAutoFlowInjected: true),
            RawInputEvent.KeyDown(20, VirtualKey.F12, isStopShortcutEvent: true),
            RawInputEvent.KeyDown(30, VirtualKey.RightControl),
            RawInputEvent.MouseWheel(40, 200, 300, -120)
        ];
        var converter = new RecordingConverter();

        var actions = converter.Convert(
            events,
            new RecordingOptions(RecordingMode.FullTrajectory, RecordingPrecision.Low),
            [PrimaryMonitor]);

        Assert.HasCount(2, actions);
        Assert.AreEqual(VirtualKey.RightControl, ((KeyboardAction)actions[0]).Key);
        var wheel = (AutomationMouseAction)actions[1];
        Assert.AreEqual(MouseOperation.Wheel, wheel.Operation);
        Assert.AreEqual(-120, wheel.WheelDelta);
        AssertFixedWait(wheel, 10);
    }

    [TestMethod]
    public void Convert_StopShortcut_RemovesTrailingControlAndAltSequence()
    {
        RawInputEvent[] events =
        [
            RawInputEvent.KeyDown(10, VirtualKey.LeftControl),
            RawInputEvent.KeyDown(20, VirtualKey.RightAlt),
            RawInputEvent.KeyDown(30, VirtualKey.F12, isStopShortcutEvent: true)
        ];
        var converter = new RecordingConverter();

        var actions = converter.Convert(
            events,
            new RecordingOptions(RecordingMode.FullTrajectory, RecordingPrecision.Standard),
            [PrimaryMonitor]);

        Assert.IsEmpty(actions);
    }

    [TestMethod]
    public void SamplingPolicy_MapsPrecisionToExpectedIntervals()
    {
        Assert.AreEqual(8, MouseSamplingPolicy.GetMinimumIntervalMs(RecordingPrecision.High));
        Assert.AreEqual(20, MouseSamplingPolicy.GetMinimumIntervalMs(RecordingPrecision.Standard));
        Assert.AreEqual(50, MouseSamplingPolicy.GetMinimumIntervalMs(RecordingPrecision.Low));
    }

    private static void AssertFixedWait(AutomationAction action, int milliseconds)
    {
        Assert.AreEqual(WaitMode.Fixed, action.BeforeWait.Mode);
        Assert.AreEqual(milliseconds, action.BeforeWait.DurationMs);
        Assert.AreEqual(milliseconds, action.BeforeWait.OriginalDurationMs);
    }
}
