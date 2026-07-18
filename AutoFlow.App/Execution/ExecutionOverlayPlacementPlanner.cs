using AutoFlow.Core.Displays;
using AutoFlow.Core.Input;

namespace AutoFlow.App.Execution;

public readonly record struct ScreenRectangle(int Left, int Top, int Width, int Height)
{
    public int Right => Left + Width;

    public int Bottom => Top + Height;

    public bool Contains(ScreenPoint point, int padding = 0) =>
        point.X >= Left - padding && point.X <= Right + padding &&
        point.Y >= Top - padding && point.Y <= Bottom + padding;
}

public static class ExecutionOverlayPlacementPlanner
{
    private const int ScreenMargin = 20;
    private const int TargetPadding = 28;

    public static ScreenRectangle? Choose(
        ScreenRectangle current,
        int overlayWidth,
        int overlayHeight,
        IReadOnlyList<DisplayMonitorSnapshot> monitors,
        IReadOnlyList<ScreenPoint> actionPath)
    {
        ArgumentNullException.ThrowIfNull(monitors);
        ArgumentNullException.ThrowIfNull(actionPath);
        if (!Conflicts(current, actionPath))
        {
            return current;
        }

        foreach (var monitor in monitors)
        {
            foreach (var candidate in CreateCandidates(monitor, overlayWidth, overlayHeight))
            {
                if (!Conflicts(candidate, actionPath))
                {
                    return candidate;
                }
            }
        }

        return null;
    }

    private static IEnumerable<ScreenRectangle> CreateCandidates(
        DisplayMonitorSnapshot monitor,
        int width,
        int height)
    {
        var left = monitor.Left + ScreenMargin;
        var right = monitor.Left + monitor.Width - width - ScreenMargin;
        var top = monitor.Top + ScreenMargin;
        var bottom = monitor.Top + monitor.Height - height - ScreenMargin;
        yield return new ScreenRectangle(right, top, width, height);
        yield return new ScreenRectangle(left, top, width, height);
        yield return new ScreenRectangle(right, bottom, width, height);
        yield return new ScreenRectangle(left, bottom, width, height);
    }

    private static bool Conflicts(
        ScreenRectangle rectangle,
        IReadOnlyList<ScreenPoint> actionPath)
    {
        if (actionPath.Any(point => rectangle.Contains(point, TargetPadding)))
        {
            return true;
        }

        return actionPath.Count >= 2 && IntersectsLine(
            Expand(rectangle, TargetPadding),
            actionPath[0],
            actionPath[1]);
    }

    private static ScreenRectangle Expand(ScreenRectangle rectangle, int padding) => new(
        rectangle.Left - padding,
        rectangle.Top - padding,
        rectangle.Width + padding * 2,
        rectangle.Height + padding * 2);

    private static bool IntersectsLine(
        ScreenRectangle rectangle,
        ScreenPoint start,
        ScreenPoint end)
    {
        if (rectangle.Contains(start) || rectangle.Contains(end))
        {
            return true;
        }

        var topLeft = new ScreenPoint(rectangle.Left, rectangle.Top);
        var topRight = new ScreenPoint(rectangle.Right, rectangle.Top);
        var bottomRight = new ScreenPoint(rectangle.Right, rectangle.Bottom);
        var bottomLeft = new ScreenPoint(rectangle.Left, rectangle.Bottom);
        return LinesIntersect(start, end, topLeft, topRight) ||
            LinesIntersect(start, end, topRight, bottomRight) ||
            LinesIntersect(start, end, bottomRight, bottomLeft) ||
            LinesIntersect(start, end, bottomLeft, topLeft);
    }

    private static bool LinesIntersect(
        ScreenPoint a,
        ScreenPoint b,
        ScreenPoint c,
        ScreenPoint d)
    {
        static long Cross(ScreenPoint p, ScreenPoint q, ScreenPoint r) =>
            (long)(q.X - p.X) * (r.Y - p.Y) -
            (long)(q.Y - p.Y) * (r.X - p.X);

        var first = Cross(a, b, c);
        var second = Cross(a, b, d);
        var third = Cross(c, d, a);
        var fourth = Cross(c, d, b);
        return ((first <= 0 && second >= 0) || (first >= 0 && second <= 0)) &&
            ((third <= 0 && fourth >= 0) || (third >= 0 && fourth <= 0));
    }
}
