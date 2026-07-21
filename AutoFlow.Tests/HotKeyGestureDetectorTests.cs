using AutoFlow.Core.HotKeys;
using AutoFlow.Core.Input;
using AutoFlow.Windows.HotKeys;

namespace AutoFlow.Tests;

[TestClass]
public sealed class HotKeyGestureDetectorTests
{
    [TestMethod]
    public void Process_ControlAltF7_ReturnsCombinationOnMainKeyDown()
    {
        var detector = new HotKeyGestureDetector();

        Assert.IsNull(detector.Process(VirtualKey.LeftControl, true));
        Assert.IsNull(detector.Process(VirtualKey.RightAlt, true));
        var gesture = detector.Process(VirtualKey.F7, true);

        Assert.IsNotNull(gesture);
        Assert.AreEqual(HotKeyModifiers.Control | HotKeyModifiers.Alt, gesture.Modifiers);
        Assert.AreEqual(VirtualKey.F7, gesture.Key);
    }

    [TestMethod]
    public void Process_AfterModifierRelease_DoesNotReturnStaleCombination()
    {
        var detector = new HotKeyGestureDetector();
        detector.Process(VirtualKey.LeftControl, true);
        detector.Process(VirtualKey.LeftControl, false);

        Assert.IsNull(detector.Process(VirtualKey.F7, true));
    }
}
