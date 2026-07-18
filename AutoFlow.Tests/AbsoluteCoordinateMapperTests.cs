using AutoFlow.Core.Input;
using AutoFlow.Windows.Displays;

namespace AutoFlow.Tests;

[TestClass]
public sealed class AbsoluteCoordinateMapperTests
{
    [TestMethod]
    public void Normalize_WithNegativeVirtualDesktop_MapsInclusiveEdges()
    {
        var bounds = new VirtualScreenBounds(-1920, -1080, 3840, 2160);

        var topLeft = AbsoluteCoordinateMapper.Normalize(new ScreenPoint(-1920, -1080), bounds);
        var bottomRight = AbsoluteCoordinateMapper.Normalize(new ScreenPoint(1919, 1079), bounds);

        Assert.AreEqual(new NormalizedScreenPoint(0, 0), topLeft);
        Assert.AreEqual(new NormalizedScreenPoint(65535, 65535), bottomRight);
    }

    [TestMethod]
    public void Normalize_WhenPointIsOutsideVirtualDesktop_Throws()
    {
        var bounds = new VirtualScreenBounds(0, 0, 1920, 1080);

        Assert.ThrowsExactly<ArgumentOutOfRangeException>(
            () => AbsoluteCoordinateMapper.Normalize(new ScreenPoint(1920, 500), bounds));
    }

    [TestMethod]
    public void Normalize_WhenVirtualDesktopSizeIsInvalid_Throws()
    {
        var bounds = new VirtualScreenBounds(0, 0, 0, 1080);

        Assert.ThrowsExactly<InvalidOperationException>(
            () => AbsoluteCoordinateMapper.Normalize(new ScreenPoint(0, 0), bounds));
    }
}
