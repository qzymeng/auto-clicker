using AutoFlow.Core.Input;
using AutoFlow.Windows.Input;
using AutoFlow.Windows.Native;

namespace AutoFlow.Tests;

[TestClass]
public sealed class KeyboardInputServiceTests
{
    [TestMethod]
    public void PressChord_PressesInGivenOrderAndReleasesInReverseOrder()
    {
        var sender = new CapturingInputSender();
        var service = new KeyboardInputService(sender);

        service.PressChord([VirtualKey.LeftControl, VirtualKey.LeftShift, VirtualKey.S]);

        Assert.HasCount(6, sender.LastBatch);
        CollectionAssert.AreEqual(
            new ushort[]
            {
                (ushort)VirtualKey.LeftControl,
                (ushort)VirtualKey.LeftShift,
                (ushort)VirtualKey.S,
                (ushort)VirtualKey.S,
                (ushort)VirtualKey.LeftShift,
                (ushort)VirtualKey.LeftControl
            },
            sender.LastBatch.Select(input => input.Data.Keyboard.VirtualKey).ToArray());
        Assert.IsTrue(sender.LastBatch.Take(3).All(
            input => !input.Data.Keyboard.Flags.HasFlag(KeyboardInputFlags.KeyUp)));
        Assert.IsTrue(sender.LastBatch.Skip(3).All(
            input => input.Data.Keyboard.Flags.HasFlag(KeyboardInputFlags.KeyUp)));
    }

    [TestMethod]
    public void KeyDown_WithRightControl_AddsExtendedFlagAndInjectionMarker()
    {
        var sender = new CapturingInputSender();
        var service = new KeyboardInputService(sender);

        service.KeyDown(VirtualKey.RightControl);

        Assert.HasCount(1, sender.LastBatch);
        var input = sender.LastBatch[0];
        Assert.AreEqual(NativeInputType.Keyboard, input.Type);
        Assert.IsTrue(input.Data.Keyboard.Flags.HasFlag(KeyboardInputFlags.ExtendedKey));
        Assert.AreEqual((nuint)InputInjectionMarker.Value, input.Data.Keyboard.ExtraInfo);
    }

    [TestMethod]
    public void PressKey_WithUnknownVirtualKey_Throws()
    {
        var service = new KeyboardInputService(new CapturingInputSender());

        Assert.ThrowsExactly<ArgumentOutOfRangeException>(
            () => service.PressKey((VirtualKey)0xFFFF));
    }
}
