using System.Runtime.InteropServices;
using AutoFlow.Windows.Native;

namespace AutoFlow.Tests;

[TestClass]
public sealed class NativeInputLayoutTests
{
    [TestMethod]
    public void NativeInput_HasWindowsCompatibleSizeAndUnionOffset()
    {
        var expectedSize = IntPtr.Size == 8 ? 40 : 28;
        var expectedDataOffset = IntPtr.Size == 8 ? 8 : 4;

        Assert.AreEqual(expectedSize, Marshal.SizeOf<NativeInput>());
        Assert.AreEqual(
            new IntPtr(expectedDataOffset),
            Marshal.OffsetOf<NativeInput>(nameof(NativeInput.Data)));
    }

    [TestMethod]
    public void NativeDisplayTypes_HaveWindowsCompatibleSizes()
    {
        Assert.AreEqual(16, Marshal.SizeOf<NativeRect>());
        Assert.AreEqual(104, Marshal.SizeOf<NativeMonitorInfo>());
    }
}
