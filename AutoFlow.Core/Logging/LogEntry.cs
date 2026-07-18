namespace AutoFlow.Core.Logging;

public sealed record LogEntry(
    DateTimeOffset Timestamp,
    LogLevel Level,
    string EventId,
    string Message,
    string? Exception);
