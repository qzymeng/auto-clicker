namespace AutoFlow.Core.Automation.Models;

public abstract class AutomationAction
{
    public Guid Id { get; init; } = Guid.NewGuid();

    public abstract ActionType Type { get; }

    public string Name { get; set; } = string.Empty;

    public bool IsEnabled { get; set; } = true;

    public WaitConfiguration BeforeWait { get; set; } = new();

    public WaitConfiguration AfterWait { get; set; } = new();

    public FailurePolicy FailurePolicy { get; set; } = new();

    public ActionSource Source { get; set; }
}
