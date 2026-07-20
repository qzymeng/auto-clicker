namespace AutoFlow.Core.Execution;

public sealed class ExecutionRunOptions
{
    public Guid? ExecutionId { get; init; }

    public bool StartPaused { get; init; }

    public bool ConfirmInfiniteGroupWithFollowingActions { get; init; }
}
