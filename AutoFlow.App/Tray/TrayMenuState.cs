using AutoFlow.Core.Execution;

namespace AutoFlow.App.Tray;

public sealed record TrayMenuState(bool CanPause, bool CanResume, bool CanStop)
{
    public static TrayMenuState FromExecutionState(ExecutionState state) => state switch
    {
        ExecutionState.Running or ExecutionState.WaitingForTarget => new(true, false, true),
        ExecutionState.Paused => new(false, true, true),
        ExecutionState.Starting => new(false, false, true),
        _ => new(false, false, false)
    };
}
