namespace AutoFlow.Storage.Logging;

public sealed record ExecutionLogSummary(
    Guid ExecutionId,
    Guid PresetId,
    string PresetName,
    DateTimeOffset? StartedAt,
    DateTimeOffset? EndedAt,
    string FinalResult,
    int LoopCount,
    int ExecutedActionCount,
    int FailedActionCount,
    long TotalDurationMs);
