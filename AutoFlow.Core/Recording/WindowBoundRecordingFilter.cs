using AutoFlow.Core.Windows;

namespace AutoFlow.Core.Recording;

public static class WindowBoundRecordingFilter
{
    public static IReadOnlyList<RawInputEvent> RemoveOutsideMouseClicks(
        IReadOnlyList<RawInputEvent> events,
        WindowClientBounds bounds)
    {
        ArgumentNullException.ThrowIfNull(events);
        ArgumentNullException.ThrowIfNull(bounds);
        return events.Where(input => !ShouldIgnore(input, bounds)).ToArray();
    }

    public static bool ShouldIgnore(RawInputEvent input, WindowClientBounds bounds)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(bounds);
        return input.Kind is RawInputEventKind.MouseButtonDown or RawInputEventKind.MouseButtonUp &&
            !Contains(bounds, input.ScreenX, input.ScreenY);
    }

    private static bool Contains(WindowClientBounds bounds, int screenX, int screenY) =>
        screenX >= bounds.Left && screenX < bounds.Left + bounds.Width &&
        screenY >= bounds.Top && screenY < bounds.Top + bounds.Height;
}
