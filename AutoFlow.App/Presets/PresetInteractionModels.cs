using AutoFlow.Core.Automation.Presets;

namespace AutoFlow.App.Presets;

public sealed record NewPresetInput(string Name, string? Description, string? Category = null);

public enum UnsavedChangesChoice
{
    Save,
    Discard,
    Cancel
}

public interface IPresetInteractionService
{
    NewPresetInput? RequestNewPreset();

    UnsavedChangesChoice ConfirmUnsavedChanges(string presetName);

    string? SelectImportFile();

    string? SelectExportFile(string suggestedFileName);

    PresetImportConflictResolution ConfirmImportConflict(string presetName);

    bool ConfirmInfiniteExecutionRisk();

    bool ConfirmMonitorNotFound(string monitorName);

    bool ConfirmDeletePreset(string presetName);

    void ShowError(string message);

    void ShowInformation(string message);
}
