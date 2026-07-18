using AutoFlow.App.Editor;

namespace AutoFlow.App.Recording;

public interface IRecordingWorkflowService
{
    Task RecordAsync(
        ActionEditorViewModel editor,
        Func<Task<bool>> saveBeforeElevationAsync);
}
