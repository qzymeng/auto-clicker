namespace AutoFlow.Core.Execution.Preflight;

public sealed class ExecutionPreflightReport
{
    public List<ExecutionPreflightIssue> Issues { get; } = [];

    public bool IsBlocked => Issues.Any(issue => issue.Severity == PreflightSeverity.Blocking);

    public bool HasWarnings => Issues.Any(issue => issue.Severity == PreflightSeverity.Warning);
}
