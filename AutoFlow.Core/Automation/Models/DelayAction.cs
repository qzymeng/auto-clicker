namespace AutoFlow.Core.Automation.Models;

public sealed class DelayAction : AutomationAction
{
    public override ActionType Type => ActionType.Delay;

    public int DurationMs { get; set; }
}
