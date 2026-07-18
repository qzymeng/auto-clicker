namespace AutoFlow.Core.Automation.Models;

public sealed class LoopConfiguration
{
    public LoopMode Mode { get; set; } = LoopMode.Once;

    public int Count { get; set; } = 1;

    public int DurationMs { get; set; }
}
