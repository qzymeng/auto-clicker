using AutoFlow.Core.Automation.Models;

namespace AutoFlow.Core.Displays;

public sealed record DisplayMonitorSnapshot(
    string DeviceName,
    int Left,
    int Top,
    int Width,
    int Height,
    uint DpiX,
    uint DpiY)
{
    public bool Contains(int screenX, int screenY)
    {
        return screenX >= Left &&
            screenX < Left + Width &&
            screenY >= Top &&
            screenY < Top + Height;
    }

    public TargetPosition CreateTargetPosition(int screenX, int screenY)
    {
        if (!Contains(screenX, screenY))
        {
            throw new ArgumentOutOfRangeException(
                nameof(screenX),
                "屏幕坐标不在该显示器范围内。");
        }

        return new TargetPosition
        {
            CoordinateSpace = CoordinateSpace.Monitor,
            MonitorDeviceName = DeviceName,
            X = screenX - Left,
            Y = screenY - Top,
            RecordedWidth = Width,
            RecordedHeight = Height,
            DpiX = DpiX,
            DpiY = DpiY
        };
    }
}
