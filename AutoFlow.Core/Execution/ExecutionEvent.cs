using AutoFlow.Core.Automation.Models;

namespace AutoFlow.Core.Execution;

public enum ExecutionEventKind
{
    TaskStarted,
    TaskCompleted,
    TaskStopped,
    TaskFailed,
    ActionStarted,
    ActionSucceeded,
    ActionRetrying,
    ActionSkipped,
    ActionFailed,
    UserPauseStarted,
    UserPauseEnded,
    TargetWaitStarted,
    TargetWaitEnded
}

public sealed record ExecutionEvent(
    DateTimeOffset Timestamp,
    ExecutionEventKind Kind,
    Guid ExecutionId,
    Guid PresetId,
    string PresetName,
    Guid? ActionId = null,
    int? ActionIndex = null,
    string? ActionName = null,
    ActionType? ActionType = null,
    int RetryCount = 0,
    long? DurationMs = null,
    string? Message = null,
    int LoopIndex = 0);
