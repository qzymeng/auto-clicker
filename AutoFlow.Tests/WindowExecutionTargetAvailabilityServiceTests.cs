using AutoFlow.Core.Automation.Models;
using AutoFlow.Core.Windows;
using AutoFlow.Core.Execution;
using AutoFlow.Core.Input;
using AutoFlow.Windows.Windows;

namespace AutoFlow.Tests;

[TestClass]
public sealed class WindowExecutionTargetAvailabilityServiceTests
{
    [TestMethod]
    public void Check_WhenGlobalScreen_ReturnsAvailableWithoutCatalogLookup()
    {
        var catalog = new FakeWindowCatalog();
        var service = new WindowExecutionTargetAvailabilityService(
            catalog,
            foregroundWindowProvider: () => IntPtr.Zero);

        var result = service.Check(new AutomationPreset { TargetMode = TargetMode.GlobalScreen });

        Assert.IsTrue(result.IsAvailable);
        Assert.AreEqual(0, catalog.LookupCount);
    }

    [TestMethod]
    public void Check_WhenWindowTargetHasSingleMatch_ReturnsAvailable()
    {
        var window = CreateWindow("目标窗口");
        var catalog = new FakeWindowCatalog(window);
        var service = new WindowExecutionTargetAvailabilityService(
            catalog,
            foregroundWindowProvider: () => window.Handle);

        var result = service.Check(CreateWindowPreset("目标窗口"));

        Assert.IsTrue(result.IsAvailable);
    }

    [TestMethod]
    public void Check_WhenWindowTargetIsMissing_ReturnsUnavailableReason()
    {
        var service = new WindowExecutionTargetAvailabilityService(
            new FakeWindowCatalog(),
            foregroundWindowProvider: () => IntPtr.Zero);

        var result = service.Check(CreateWindowPreset("目标窗口"));

        Assert.IsFalse(result.IsAvailable);
        StringAssert.Contains(result.Reason!, "未找到");
    }

    [TestMethod]
    public void Check_WhenMatchedWindowIsNotForeground_ReturnsUnavailable()
    {
        var window = CreateWindow("目标窗口");
        var service = new WindowExecutionTargetAvailabilityService(
            new FakeWindowCatalog(window),
            foregroundWindowProvider: () => new IntPtr(999));

        var result = service.Check(CreateWindowPreset("目标窗口"));

        Assert.IsFalse(result.IsAvailable);
        StringAssert.Contains(result.Reason!, "前台");
    }

    [TestMethod]
    public void Check_WhenMousePointIsOutsideClient_ReturnsUnavailable()
    {
        var window = CreateWindow("目标窗口");
        var service = new WindowExecutionTargetAvailabilityService(
            new FakeWindowCatalog(window),
            new PassthroughTargetResolver(),
            () => window.Handle);
        var action = new MouseAction
        {
            Operation = MouseOperation.Click,
            Target = new TargetPosition { X = 50, Y = 50 }
        };

        var result = service.Check(CreateWindowPreset("目标窗口"), action);

        Assert.IsFalse(result.IsAvailable);
        StringAssert.Contains(result.Reason!, "客户区");
    }

    [TestMethod]
    public void Check_WhenDragEndIsOutsideClient_ReturnsUnavailable()
    {
        var window = CreateWindow("目标窗口");
        var service = new WindowExecutionTargetAvailabilityService(
            new FakeWindowCatalog(window),
            new PassthroughTargetResolver(),
            () => window.Handle);
        var action = new MouseAction
        {
            Operation = MouseOperation.Drag,
            Target = new TargetPosition { X = 200, Y = 200 },
            EndTarget = new TargetPosition { X = 950, Y = 200 }
        };

        var result = service.Check(CreateWindowPreset("目标窗口"), action);

        Assert.IsFalse(result.IsAvailable);
        StringAssert.Contains(result.Reason!, "拖拽终点");
    }

    private static AutomationPreset CreateWindowPreset(string title) => new()
    {
        TargetMode = TargetMode.WindowPresent,
        WindowTarget = new WindowTargetDefinition
        {
            WindowTitle = title,
            TitleMatchMode = WindowTitleMatchMode.Exact
        }
    };

    private static WindowSnapshot CreateWindow(string title) => new(
        new IntPtr(123),
        title,
        "TestClass",
        "test",
        "C:\\test.exe",
        new WindowClientBounds(100, 100, 800, 600));

    private sealed class FakeWindowCatalog(params WindowSnapshot[] windows) : IWindowCatalogService
    {
        public int LookupCount { get; private set; }

        public IReadOnlyList<WindowSnapshot> GetVisibleWindows()
        {
            LookupCount++;
            return windows;
        }

        public WindowSnapshot? GetWindowAtScreenPoint(int screenX, int screenY) => null;
    }

    private sealed class PassthroughTargetResolver : ITargetPositionResolver
    {
        public ScreenPoint Resolve(TargetPosition target) => new(target.X, target.Y);
    }
}
