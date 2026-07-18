using AutoFlow.Core.Automation.Validation;

namespace AutoFlow.Core.Execution;

public sealed class AutomationValidationException : Exception
{
    public AutomationValidationException(IReadOnlyList<ValidationIssue> issues)
        : base(string.Join(Environment.NewLine, issues.Select(issue => issue.Message)))
    {
        Issues = issues;
    }

    public IReadOnlyList<ValidationIssue> Issues { get; }
}
