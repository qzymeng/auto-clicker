namespace AutoFlow.Core.Automation.Models;

public sealed class ActionGroup : AutomationAction
{
    public override ActionType Type => ActionType.ActionGroup;

    public List<AutomationAction> Actions { get; set; } = [];

    public LoopConfiguration Loop { get; set; } = new();
}
