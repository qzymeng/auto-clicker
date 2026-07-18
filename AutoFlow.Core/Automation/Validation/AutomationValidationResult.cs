namespace AutoFlow.Core.Automation.Validation;

public enum ValidationSeverity
{
    Warning,
    Error
}

public sealed record ValidationIssue(
    ValidationSeverity Severity,
    string Code,
    string Message,
    Guid? ActionId = null);

public sealed class AutomationValidationResult
{
    private readonly List<ValidationIssue> _issues = [];

    public IReadOnlyList<ValidationIssue> Issues => _issues;

    public bool HasErrors => _issues.Any(issue => issue.Severity == ValidationSeverity.Error);

    internal void AddError(string code, string message, Guid? actionId = null)
    {
        _issues.Add(new ValidationIssue(ValidationSeverity.Error, code, message, actionId));
    }

    internal void AddWarning(string code, string message, Guid? actionId = null)
    {
        _issues.Add(new ValidationIssue(ValidationSeverity.Warning, code, message, actionId));
    }
}
