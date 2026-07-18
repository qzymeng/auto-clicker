namespace AutoFlow.Core.Automation.Models;

public sealed class TextInputAction : AutomationAction
{
    public override ActionType Type => ActionType.TextInput;

    public string Text { get; set; } = string.Empty;
}
