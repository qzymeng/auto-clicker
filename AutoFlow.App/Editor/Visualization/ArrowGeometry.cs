namespace AutoFlow.App.Editor.Visualization;

public sealed record ArrowHead(ScreenPoint Tip, ScreenPoint WingA, ScreenPoint WingB);

public static class ArrowGeometry
{
    public static ArrowHead? Create(ScreenPoint start, ScreenPoint end, double size)
    {
        var deltaX = end.X - start.X;
        var deltaY = end.Y - start.Y;
        var length = Math.Sqrt((double)deltaX * deltaX + (double)deltaY * deltaY);
        if (length < 1 || size <= 0)
        {
            return null;
        }

        var unitX = deltaX / length;
        var unitY = deltaY / length;
        var baseX = end.X - unitX * size;
        var baseY = end.Y - unitY * size;
        var halfWidth = size * 0.55;
        var perpendicularX = -unitY;
        var perpendicularY = unitX;

        return new ArrowHead(
            end,
            new ScreenPoint(
                (int)Math.Round(baseX + perpendicularX * halfWidth),
                (int)Math.Round(baseY + perpendicularY * halfWidth)),
            new ScreenPoint(
                (int)Math.Round(baseX - perpendicularX * halfWidth),
                (int)Math.Round(baseY - perpendicularY * halfWidth)));
    }
}
