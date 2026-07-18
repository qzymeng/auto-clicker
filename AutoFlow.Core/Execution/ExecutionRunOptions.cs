namespace AutoFlow.Core.Execution;

public sealed class ExecutionRunOptions
{
    public bool StartPaused { get; init; }

    public bool ConfirmInfiniteGroupWithFollowingActions { get; init; }
}
