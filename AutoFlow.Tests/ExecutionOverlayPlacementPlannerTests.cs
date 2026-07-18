using AutoFlow.App.Execution;
using AutoFlow.Core.Displays;
using AutoFlow.Core.Input;

namespace AutoFlow.Tests;

[TestClass]
public sealed class ExecutionOverlayPlacementPlannerTests
{
    private static readonly DisplayMonitorSnapshot Monitor = new(
        "MAIN", 0, 0, 1920, 1080, 96, 96);

    [TestMethod]
    public void Choose_WhenCurrentPositionDoesNotCoverTarget_KeepsCurrentPosition()
    {
        var current = new ScreenRectangle(20, 20, 520, 130);

        var result = ExecutionOverlayPlacementPlanner.Choose(
            current, 520, 130, [Monitor], [new ScreenPoint(900, 500)]);

        Assert.AreEqual(current, result);
    }

    [TestMethod]
    public void Choose_WhenCurrentPositionCoversTarget_MovesToSafeCorner()
    {
        var current = new ScreenRectangle(20, 20, 520, 130);

        var result = ExecutionOverlayPlacementPlanner.Choose(
            current, 520, 130, [Monitor], [new ScreenPoint(100, 80)]);

        Assert.IsNotNull(result);
        Assert.AreNotEqual(current, result);
        Assert.IsFalse(result.Value.Contains(new ScreenPoint(100, 80), 28));
    }

    [TestMethod]
    public void Choose_WhenDragLineCrossesCurrentPosition_MovesAwayFromLine()
    {
        var current = new ScreenRectangle(700, 20, 520, 130);

        var result = ExecutionOverlayPlacementPlanner.Choose(
            current,
            520,
            130,
            [Monitor],
            [new ScreenPoint(0, 80), new ScreenPoint(1919, 80)]);

        Assert.IsNotNull(result);
        Assert.AreNotEqual(current, result);
    }

    [TestMethod]
    public void Choose_WhenOverlayCannotFitWithoutCollision_ReturnsNull()
    {
        var tinyMonitor = new DisplayMonitorSnapshot("TINY", 0, 0, 100, 100, 96, 96);

        var result = ExecutionOverlayPlacementPlanner.Choose(
            new ScreenRectangle(0, 0, 100, 100),
            100,
            100,
            [tinyMonitor],
            [new ScreenPoint(50, 50)]);

        Assert.IsNull(result);
    }
}
