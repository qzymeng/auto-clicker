namespace AutoFlow.Core.Automation.Models;

public sealed class TargetPosition
{
    public CoordinateSpace CoordinateSpace { get; set; } = CoordinateSpace.Monitor;

    public string MonitorDeviceName { get; set; } = string.Empty;

    public int X { get; set; }

    public int Y { get; set; }

    public int RecordedWidth { get; set; }

    public int RecordedHeight { get; set; }

    public uint DpiX { get; set; } = 96;

    public uint DpiY { get; set; } = 96;
}
