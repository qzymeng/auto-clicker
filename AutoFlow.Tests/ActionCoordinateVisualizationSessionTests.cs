using AutoFlow.App.Editor.Visualization;
using AutoFlow.Core.Automation.Models;
using AutoFlow.Core.Displays;
using AutoFlow.Core.Windows;
using AutomationMouseAction = AutoFlow.Core.Automation.Models.MouseAction;

namespace AutoFlow.Tests;

[TestClass]
public sealed class ActionCoordinateVisualizationSessionTests
{
    private static readonly DisplayMonitorSnapshot[] Monitors =
    [
        new("LEFT", -1280, 0, 1280, 1024, 96, 96),
        new("MAIN", 0, 0, 1920, 1080, 120, 120)
    ];

    [TestMethod]
    public void Apply_WhenPointMovesAcrossMonitors_WritesMonitorLocalCoordinates()
    {
        var action = CreateAction(MouseOperation.Click, CreatePosition("MAIN", 100, 200));
        var session = new ActionCoordinateVisualizationSession(
            action,
            TargetMode.GlobalScreen,
            Monitors);

        session.MoveMarker(VisualizationMarkerKind.Target, -1200, 50);

        Assert.AreEqual(100, action.Target!.X, "Dragging must not mutate the action before Apply.");
        session.Apply();
        Assert.AreEqual("LEFT", action.Target.MonitorDeviceName);
        Assert.AreEqual(80, action.Target.X);
        Assert.AreEqual(50, action.Target.Y);
        Assert.AreEqual(1280, action.Target.RecordedWidth);
    }

    [TestMethod]
    public void Apply_WhenEditingDrag_WritesBothEndpoints()
    {
        var action = CreateAction(
            MouseOperation.Drag,
            CreatePosition("MAIN", 10, 20),
            CreatePosition("MAIN", 30, 40));
        var session = new ActionCoordinateVisualizationSession(
            action,
            TargetMode.WindowPresent,
            Monitors);

        session.MoveMarker(VisualizationMarkerKind.Target, 100, 200);
        session.MoveMarker(VisualizationMarkerKind.End, 300, 400);
        session.Apply();

        Assert.AreEqual(100, action.Target!.X);
        Assert.AreEqual(200, action.Target.Y);
        Assert.AreEqual(300, action.EndTarget!.X);
        Assert.AreEqual(400, action.EndTarget.Y);
    }

    [TestMethod]
    public void MoveMarker_WhenWindowBound_ClampsToClientBoundsAndWritesClientCoordinates()
    {
        var bounds = new WindowClientBounds(-500, 100, 400, 300);
        var action = CreateAction(
            MouseOperation.Click,
            CreateClientPosition(20, 30, bounds));
        var session = new ActionCoordinateVisualizationSession(
            action,
            TargetMode.WindowBound,
            Monitors,
            bounds);

        session.MoveMarker(VisualizationMarkerKind.Target, 50, 50);

        Assert.AreEqual(-101, session.TargetPoint.X);
        Assert.AreEqual(100, session.TargetPoint.Y);
        session.Apply();
        Assert.AreEqual(CoordinateSpace.WindowClient, action.Target!.CoordinateSpace);
        Assert.AreEqual(399, action.Target.X);
        Assert.AreEqual(0, action.Target.Y);
        Assert.AreEqual(400, action.Target.RecordedWidth);
        Assert.AreEqual(300, action.Target.RecordedHeight);
    }

    [TestMethod]
    public void Constructor_WhenNotApplied_LeavesOriginalActionUntouched()
    {
        var action = CreateAction(MouseOperation.Click, CreatePosition("MAIN", 10, 20));
        var session = new ActionCoordinateVisualizationSession(
            action,
            TargetMode.GlobalScreen,
            Monitors);

        session.MoveMarker(VisualizationMarkerKind.Target, 500, 600);

        Assert.AreEqual(10, action.Target!.X);
        Assert.AreEqual(20, action.Target.Y);
    }

    [TestMethod]
    public void CreateArrow_WhenHorizontal_PointsArrowheadTowardEnd()
    {
        var arrow = ArrowGeometry.Create(new ScreenPoint(10, 20), new ScreenPoint(110, 20), 12);

        Assert.IsNotNull(arrow);
        Assert.AreEqual(new ScreenPoint(110, 20), arrow.Tip);
        Assert.AreEqual(98, arrow.WingA.X);
        Assert.AreEqual(98, arrow.WingB.X);
        Assert.AreEqual(13, Math.Min(arrow.WingA.Y, arrow.WingB.Y));
        Assert.AreEqual(27, Math.Max(arrow.WingA.Y, arrow.WingB.Y));
    }

    private static AutomationMouseAction CreateAction(
        MouseOperation operation,
        TargetPosition target,
        TargetPosition? endTarget = null) => new()
        {
            Operation = operation,
            Target = target,
            EndTarget = endTarget
        };

    private static TargetPosition CreatePosition(string monitor, int x, int y) => new()
    {
        CoordinateSpace = CoordinateSpace.Monitor,
        MonitorDeviceName = monitor,
        X = x,
        Y = y,
        RecordedWidth = 1920,
        RecordedHeight = 1080,
        DpiX = 96,
        DpiY = 96
    };

    private static TargetPosition CreateClientPosition(
        int x,
        int y,
        WindowClientBounds bounds) => new()
        {
            CoordinateSpace = CoordinateSpace.WindowClient,
            X = x,
            Y = y,
            RecordedWidth = bounds.Width,
            RecordedHeight = bounds.Height,
            DpiX = 96,
            DpiY = 96
        };
}
