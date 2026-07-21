namespace AutoFlow.Core.Execution.Preflight;

public sealed record ExecutionPreflightIssue(
    PreflightSeverity Severity,
    string Code,
    string Message,
    string? SuggestedAction = null);
