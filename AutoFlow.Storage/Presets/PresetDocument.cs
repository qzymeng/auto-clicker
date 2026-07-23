using AutoFlow.Core.Automation.Models;
using AutoFlow.Core.Automation.Presets;

namespace AutoFlow.Storage.Presets;

internal sealed class PresetDocument
{
    public int SchemaVersion { get; set; } = PresetSchema.CurrentVersion;

    public string ApplicationVersion { get; set; } = string.Empty;

    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public string Category { get; set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public LoopConfiguration? Loop { get; set; }

    public List<AutomationAction>? Actions { get; set; }

    public TargetMode TargetMode { get; set; } = TargetMode.GlobalScreen;

    public WindowTargetDefinition? WindowTarget { get; set; }

    public DisplayEnvironmentDefinition? DisplayEnvironment { get; set; }

    public static PresetDocument FromDomain(
        AutomationPreset preset,
        string applicationVersion,
        DateTimeOffset? updatedAt = null)
    {
        return new PresetDocument
        {
            ApplicationVersion = applicationVersion,
            Id = preset.Id,
            Name = preset.Name,
            Description = preset.Description,
            Category = preset.Category,
            CreatedAt = preset.CreatedAtUtc,
            UpdatedAt = updatedAt ?? preset.UpdatedAtUtc,
            Loop = preset.Loop,
            Actions = preset.Actions,
            TargetMode = preset.TargetMode,
            WindowTarget = preset.WindowTarget,
            DisplayEnvironment = preset.DisplayEnvironment
        };
    }

    public AutomationPreset ToDomain()
    {
        return new AutomationPreset
        {
            Id = Id,
            Name = Name,
            Description = Description,
            Category = Category,
            CreatedAtUtc = CreatedAt,
            UpdatedAtUtc = UpdatedAt,
            Loop = Loop!,
            Actions = Actions!,
            TargetMode = TargetMode,
            WindowTarget = WindowTarget,
            DisplayEnvironment = DisplayEnvironment ?? new DisplayEnvironmentDefinition()
        };
    }
}
