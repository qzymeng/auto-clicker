using AutoFlow.Core.Automation.Models;

namespace AutoFlow.Core.Automation.Presets;

public enum PresetImportConflictResolution
{
    Cancel,
    Replace,
    CreateCopy
}

public enum PresetImportOutcome
{
    Imported,
    Replaced,
    CreatedCopy,
    Cancelled
}

public sealed record PresetImportResult(
    PresetImportOutcome Outcome,
    AutomationPreset? Preset);
