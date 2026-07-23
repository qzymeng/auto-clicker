namespace AutoFlow.Core.Automation.Models;

public sealed class AutomationPreset
{
    public Guid Id { get; init; } = Guid.NewGuid();

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public string Category { get; set; } = string.Empty;

    public DateTimeOffset CreatedAtUtc { get; init; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public List<AutomationAction> Actions { get; set; } = [];

    public LoopConfiguration Loop { get; set; } = new();

    public TargetMode TargetMode { get; set; } = TargetMode.GlobalScreen;

    public WindowTargetDefinition? WindowTarget { get; set; }

    public DisplayEnvironmentDefinition DisplayEnvironment { get; set; } = new();
}
