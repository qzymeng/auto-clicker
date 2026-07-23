using AutoFlow.Core.Automation.Models;

namespace AutoFlow.Core.Automation.Presets;

public interface IPresetRepository
{
    string PresetsDirectory { get; }

    Task<PresetCatalogResult> ListAsync(CancellationToken cancellationToken = default);

    Task<AutomationPreset> LoadAsync(
        Guid presetId,
        CancellationToken cancellationToken = default);

    Task SaveAsync(
        AutomationPreset preset,
        CancellationToken cancellationToken = default);

    Task<bool> ExistsAsync(
        Guid presetId,
        CancellationToken cancellationToken = default);

    Task<AutomationPreset> ReadExternalAsync(
        string sourcePath,
        CancellationToken cancellationToken = default);

    Task<PresetImportResult> ImportAsync(
        AutomationPreset preset,
        PresetImportConflictResolution conflictResolution,
        CancellationToken cancellationToken = default);

    Task ExportAsync(
        AutomationPreset preset,
        string destinationPath,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        Guid presetId,
        CancellationToken cancellationToken = default);
}
