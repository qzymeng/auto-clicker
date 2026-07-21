using AutoFlow.App.Editor;

namespace AutoFlow.App.Recording;

public interface IRecordingWorkflowService
{
    bool IsRecording => false;

    Task RecordAsync(
        ActionEditorViewModel editor,
        Func<Task<bool>> saveBeforeElevationAsync);

    void RequestStop()
    {
    }
}
