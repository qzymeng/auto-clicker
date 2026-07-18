using AutoFlow.Core.Automation.Models;
using AutoFlow.Core.Windows;
using AutoFlow.Windows.Displays;
using AutoFlow.Windows.Windows;

namespace AutoFlow.Tests;

[TestClass]
public sealed class WindowTargetPositionResolverTests
{
    [TestMethod]
    public void Resolve_AfterWindowMoves_UsesCurrentClientOrigin()
    {
        var window = CreateWindow(new WindowClientBounds(500, 300, 1000, 700));
        var resolver = new WindowTargetPositionResolver(
            new FixedWindowCatalog(window),
            CreateDefinition(),
            DisplayCoordinateAdaptation.OriginalPixels);

        var point = resolver.Resolve(CreatePosition(120, 80, 1000, 700));

        Assert.AreEqual(620, point.X);
        Assert.AreEqual(380, point.Y);
    }

    [TestMethod]
    public void Resolve_WithScale_MapsRecordedClientSizeToCurrentClientSize()
    {
        var window = CreateWindow(new WindowClientBounds(-300, 40, 2000, 1400));
        var resolver = new WindowTargetPositionResolver(
            new FixedWindowCatalog(window),
            CreateDefinition(),
            DisplayCoordinateAdaptation.Scale);

        var point = resolver.Resolve(CreatePosition(500, 350, 1000, 700));

        Assert.AreEqual(700, point.X);
        Assert.AreEqual(740, point.Y);
    }

    [TestMethod]
    public void Resolve_WhenWindowMatchIsAmbiguous_ThrowsTargetUnavailable()
    {
        var resolver = new WindowTargetPositionResolver(
            new FixedWindowCatalog(
                CreateWindow(new WindowClientBounds(0, 0, 800, 600)),
                CreateWindow(new WindowClientBounds(20, 20, 800, 600))),
            CreateDefinition(),
            DisplayCoordinateAdaptation.OriginalPixels);

        Assert.Throws<WindowTargetUnavailableException>(
            () => resolver.Resolve(CreatePosition(10, 10, 800, 600)));
    }

    private static TargetPosition CreatePosition(int x, int y, int width, int height) => new()
    {
        CoordinateSpace = CoordinateSpace.WindowClient,
        X = x,
        Y = y,
        RecordedWidth = width,
        RecordedHeight = height,
        DpiX = 96,
        DpiY = 96
    };

    private static WindowTargetDefinition CreateDefinition() => new()
    {
        ProcessName = "notepad",
        WindowClassName = "Notepad",
        WindowTitle = "目标",
        TitleMatchMode = WindowTitleMatchMode.Exact
    };

    private static WindowSnapshot CreateWindow(WindowClientBounds bounds) => new(
        new IntPtr(bounds.Left + 1000),
        "目标",
        "Notepad",
        "notepad",
        @"C:\Windows\notepad.exe",
        bounds);

    private sealed class FixedWindowCatalog(params WindowSnapshot[] windows)
        : IWindowCatalogService
    {
        public IReadOnlyList<WindowSnapshot> GetVisibleWindows() => windows;

        public WindowSnapshot? GetWindowAtScreenPoint(int screenX, int screenY) => null;
    }
}
