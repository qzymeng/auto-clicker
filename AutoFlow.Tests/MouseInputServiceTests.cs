using AutoFlow.Core.Input;
using AutoFlow.Windows.Displays;
using AutoFlow.Windows.Input;
using AutoFlow.Windows.Native;

namespace AutoFlow.Tests;

[TestClass]
public sealed class MouseInputServiceTests
{
    [TestMethod]
    public void MoveTo_UsesVirtualDesktopAbsoluteCoordinatesAndInjectionMarker()
    {
        var sender = new CapturingInputSender();
        var screen = new FixedVirtualScreenProvider(new VirtualScreenBounds(-1920, 0, 3840, 1080));
        var service = new MouseInputService(sender, screen);

        service.MoveTo(new ScreenPoint(-1920, 0));

        var input = AssertExactlyOne(sender.LastBatch);
        Assert.AreEqual(NativeInputType.Mouse, input.Type);
        Assert.AreEqual(0, input.Data.Mouse.X);
        Assert.AreEqual(0, input.Data.Mouse.Y);
        Assert.IsTrue(input.Data.Mouse.Flags.HasFlag(MouseInputFlags.Move));
        Assert.IsTrue(input.Data.Mouse.Flags.HasFlag(MouseInputFlags.Absolute));
        Assert.IsTrue(input.Data.Mouse.Flags.HasFlag(MouseInputFlags.VirtualDesk));
        Assert.AreEqual((nuint)InputInjectionMarker.Value, input.Data.Mouse.ExtraInfo);
    }

    [TestMethod]
    public void Click_WithXButton_CreatesOrderedDownUpPairs()
    {
        var sender = new CapturingInputSender();
        var service = new MouseInputService(
            sender,
            new FixedVirtualScreenProvider(new VirtualScreenBounds(0, 0, 1920, 1080)));

        service.Click(AutomationMouseButton.XButton2, count: 2);

        Assert.HasCount(4, sender.LastBatch);
        Assert.AreEqual(MouseInputFlags.XDown, sender.LastBatch[0].Data.Mouse.Flags);
        Assert.AreEqual(MouseInputFlags.XUp, sender.LastBatch[1].Data.Mouse.Flags);
        Assert.AreEqual(MouseInputFlags.XDown, sender.LastBatch[2].Data.Mouse.Flags);
        Assert.AreEqual(MouseInputFlags.XUp, sender.LastBatch[3].Data.Mouse.Flags);
        Assert.IsTrue(sender.LastBatch.All(input => input.Data.Mouse.MouseData == 0x0002));
    }

    [TestMethod]
    public void ScrollVertical_WithNegativeDelta_PreservesSignedWheelValue()
    {
        var sender = new CapturingInputSender();
        var service = new MouseInputService(
            sender,
            new FixedVirtualScreenProvider(new VirtualScreenBounds(0, 0, 1920, 1080)));

        service.ScrollVertical(-120);

        var input = AssertExactlyOne(sender.LastBatch);
        Assert.AreEqual(MouseInputFlags.Wheel, input.Data.Mouse.Flags);
        Assert.AreEqual(unchecked((uint)-120), input.Data.Mouse.MouseData);
    }

    private static NativeInput AssertExactlyOne(NativeInput[] inputs)
    {
        Assert.HasCount(1, inputs);
        return inputs[0];
    }
}

internal sealed class CapturingInputSender : INativeInputSender
{
    public NativeInput[] LastBatch { get; private set; } = [];

    public List<NativeInput[]> Batches { get; } = [];

    public void Send(NativeInput[] inputs)
    {
        LastBatch = [.. inputs];
        Batches.Add(LastBatch);
    }
}

internal sealed class FixedVirtualScreenProvider(VirtualScreenBounds bounds) : IVirtualScreenProvider
{
    public VirtualScreenBounds GetBounds() => bounds;
}
