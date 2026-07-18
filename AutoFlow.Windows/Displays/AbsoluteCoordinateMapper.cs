using AutoFlow.Core.Input;

namespace AutoFlow.Windows.Displays;

internal readonly record struct NormalizedScreenPoint(int X, int Y);

internal static class AbsoluteCoordinateMapper
{
    private const int MaximumAbsoluteCoordinate = 65535;

    public static NormalizedScreenPoint Normalize(ScreenPoint point, VirtualScreenBounds bounds)
    {
        if (bounds.Width <= 0 || bounds.Height <= 0)
        {
            throw new InvalidOperationException("Windows 返回了无效的虚拟桌面尺寸。");
        }

        var right = (long)bounds.Left + bounds.Width - 1;
        var bottom = (long)bounds.Top + bounds.Height - 1;

        if (point.X < bounds.Left || point.X > right)
        {
            throw new ArgumentOutOfRangeException(
                nameof(point),
                point.X,
                $"X 坐标必须位于虚拟桌面的 {bounds.Left} 到 {right} 之间。");
        }

        if (point.Y < bounds.Top || point.Y > bottom)
        {
            throw new ArgumentOutOfRangeException(
                nameof(point),
                point.Y,
                $"Y 坐标必须位于虚拟桌面的 {bounds.Top} 到 {bottom} 之间。");
        }

        return new NormalizedScreenPoint(
            NormalizeAxis(point.X, bounds.Left, bounds.Width),
            NormalizeAxis(point.Y, bounds.Top, bounds.Height));
    }

    private static int NormalizeAxis(int coordinate, int origin, int size)
    {
        if (size == 1)
        {
            return 0;
        }

        var offset = (long)coordinate - origin;
        return (int)Math.Round(
            offset * MaximumAbsoluteCoordinate / (double)(size - 1),
            MidpointRounding.AwayFromZero);
    }
}
