using System.Windows.Input;
using AutoFlow.App.Editor;
using AutoFlow.Core.Input;

namespace AutoFlow.Tests;

[TestClass]
public sealed class WpfVirtualKeyMapperTests
{
    [TestMethod]
    [DataRow(Key.A, VirtualKey.A)]
    [DataRow(Key.Enter, VirtualKey.Enter)]
    [DataRow(Key.LeftCtrl, VirtualKey.LeftControl)]
    [DataRow(Key.RightCtrl, VirtualKey.RightControl)]
    [DataRow(Key.LeftShift, VirtualKey.LeftShift)]
    [DataRow(Key.RightShift, VirtualKey.RightShift)]
    [DataRow(Key.LeftAlt, VirtualKey.LeftAlt)]
    [DataRow(Key.RightAlt, VirtualKey.RightAlt)]
    public void TryMap_WithSupportedKey_ReturnsVirtualKey(
        Key key,
        VirtualKey expected)
    {
        var mapped = WpfVirtualKeyMapper.TryMap(key, out var actual);

        Assert.IsTrue(mapped);
        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    public void TryMap_WithUnsupportedKey_ReturnsFalse()
    {
        Assert.IsFalse(WpfVirtualKeyMapper.TryMap(Key.None, out _));
    }
}
