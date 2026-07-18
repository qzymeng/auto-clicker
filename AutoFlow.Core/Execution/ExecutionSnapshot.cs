namespace AutoFlow.Core.Execution;

public sealed record ExecutionSnapshot(
    Guid? ExecutionId,
    ExecutionState State,
    int CurrentActionIndex,
    int TotalActionCount,
    int CurrentLoopIndex,
    string? CurrentActionName,
    TimeSpan Elapsed,
    string? StatusMessage = null);
