using AutoFlow.Core.Input;
using AutoFlow.Windows.Input;
using AutoFlow.Windows.Native;

namespace AutoFlow.Tests;

[TestClass]
public sealed class TextInputServiceTests
{
    [TestMethod]
    public void InputText_WithUnicodeAndNewline_CreatesMarkedOrderedInputs()
    {
        var sender = new CapturingInputSender();
        var service = new TextInputService(sender);

        service.InputText("你\r\nA");

        Assert.HasCount(6, sender.LastBatch);
        Assert.AreEqual('你', sender.LastBatch[0].Data.Keyboard.ScanCode);
        Assert.IsTrue(sender.LastBatch[0].Data.Keyboard.Flags.HasFlag(KeyboardInputFlags.Unicode));
        Assert.IsTrue(sender.LastBatch[1].Data.Keyboard.Flags.HasFlag(KeyboardInputFlags.KeyUp));
        Assert.AreEqual((ushort)VirtualKey.Enter, sender.LastBatch[2].Data.Keyboard.VirtualKey);
        Assert.AreEqual((ushort)0, sender.LastBatch[4].Data.Keyboard.VirtualKey);
        Assert.AreEqual('A', sender.LastBatch[4].Data.Keyboard.ScanCode);
        Assert.IsTrue(sender.LastBatch.All(
            input => input.Data.Keyboard.ExtraInfo == InputInjectionMarker.Value));
    }

    [TestMethod]
    public void InputText_WithLongText_SplitsNativeBatchesWithoutLosingCharacters()
    {
        var sender = new CapturingInputSender();
        var service = new TextInputService(sender);

        service.InputText(new string('x', 300));

        Assert.HasCount(2, sender.Batches);
        Assert.AreEqual(600, sender.Batches.Sum(batch => batch.Length));
    }
}
