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

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public LoopConfiguration? Loop { get; set; }

    public List<AutomationAction>? Actions { get; set; }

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
            CreatedAt = preset.CreatedAtUtc,
            UpdatedAt = updatedAt ?? preset.UpdatedAtUtc,
            Loop = preset.Loop,
            Actions = preset.Actions
        };
    }

    public AutomationPreset ToDomain()
    {
        return new AutomationPreset
        {
            Id = Id,
            Name = Name,
            Description = Description,
            CreatedAtUtc = CreatedAt,
            UpdatedAtUtc = UpdatedAt,
            Loop = Loop!,
            Actions = Actions!
        };
    }
}
