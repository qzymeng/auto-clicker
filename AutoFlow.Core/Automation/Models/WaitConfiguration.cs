namespace AutoFlow.Core.Automation.Models;

public sealed class WaitConfiguration
{
    public WaitMode Mode { get; set; }

    public int OriginalDurationMs { get; set; }

    public int DurationMs { get; set; }

    public int MinimumMs { get; set; }

    public int MaximumMs { get; set; }
}
