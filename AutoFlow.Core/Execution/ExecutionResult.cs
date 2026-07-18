namespace AutoFlow.Core.Execution;

public sealed record ExecutionResult(
    Guid ExecutionId,
    ExecutionState FinalState,
    bool WasStopped,
    int ExecutedActionCount,
    int FailedActionCount,
    TimeSpan Elapsed,
    string? ErrorMessage = null,
    Exception? Exception = null)
{
    public bool Succeeded => FinalState == ExecutionState.Completed && !WasStopped;
}
