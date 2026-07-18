namespace AutoFlow.Core.Execution;

public enum ExecutionState
{
    Idle,
    Starting,
    Running,
    Paused,
    WaitingForTarget,
    Stopping,
    Completed,
    Failed
}
