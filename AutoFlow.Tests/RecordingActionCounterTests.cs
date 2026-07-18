using AutoFlow.Core.Configuration;
using AutoFlow.Core.Input;
using AutoFlow.Core.Recording;

namespace AutoFlow.Tests;

[TestClass]
public sealed class RecordingActionCounterTests
{
    [TestMethod]
    public void FullTrajectory_UsesPrecisionSamplingAndFiltersInjectedEvents()
    {
        var counter = new RecordingActionCounter(
            new RecordingOptions(RecordingMode.FullTrajectory, RecordingPrecision.Standard));

        counter.Add(RawInputEvent.MouseMove(0, 10, 10));
        counter.Add(RawInputEvent.MouseMove(5, 11, 11));
        counter.Add(RawInputEvent.MouseMove(25, 20, 20));
        counter.Add(RawInputEvent.MouseButtonDown(30, 20, 20, AutomationMouseButton.Left));
        counter.Add(RawInputEvent.MouseButtonUp(40, 20, 20, AutomationMouseButton.Left));
        counter.Add(RawInputEvent.KeyDown(50, VirtualKey.A, isInjected: true));

        Assert.AreEqual(4, counter.Count);
    }

    [TestMethod]
    public void KeyPositions_CollapsesClickOrDragAndCountsOtherActions()
    {
        var counter = new RecordingActionCounter(
            new RecordingOptions(RecordingMode.KeyPositions, RecordingPrecision.High));

        counter.Add(RawInputEvent.MouseButtonDown(0, 10, 10, AutomationMouseButton.Left));
        counter.Add(RawInputEvent.MouseMove(20, 80, 80));
        counter.Add(RawInputEvent.MouseButtonUp(50, 80, 80, AutomationMouseButton.Left));
        counter.Add(RawInputEvent.KeyDown(60, VirtualKey.B));
        counter.Add(RawInputEvent.KeyUp(70, VirtualKey.B));
        counter.Add(RawInputEvent.MouseWheel(80, 80, 80, 120));

        Assert.AreEqual(4, counter.Count);
    }
}
