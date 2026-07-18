namespace AutoFlow.Core.Automation.Models;

public sealed class DisplayEnvironmentDefinition
{
    public List<RecordedDisplayMonitor> Monitors { get; set; } = [];
}

public sealed class RecordedDisplayMonitor
{
    public string DeviceName { get; set; } = string.Empty;

    public int Left { get; set; }

    public int Top { get; set; }

    public int Width { get; set; }

    public int Height { get; set; }

    public uint DpiX { get; set; } = 96;

    public uint DpiY { get; set; } = 96;
}
