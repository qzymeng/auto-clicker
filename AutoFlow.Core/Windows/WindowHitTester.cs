namespace AutoFlow.Core.Windows;

public static class WindowHitTester
{
    public static WindowSnapshot? FindTopmostAtPoint(
        IEnumerable<WindowSnapshot> windowsInZOrder,
        int screenX,
        int screenY)
    {
        ArgumentNullException.ThrowIfNull(windowsInZOrder);
        return windowsInZOrder.FirstOrDefault(window =>
            window.OuterBounds is { } bounds &&
            screenX >= bounds.Left &&
            screenX < bounds.Left + bounds.Width &&
            screenY >= bounds.Top &&
            screenY < bounds.Top + bounds.Height);
    }
}
