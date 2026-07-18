namespace AutoFlow.Core.Execution;

public sealed record ActionResult(bool Succeeded, string? ErrorMessage = null, Exception? Exception = null)
{
    public static ActionResult Success() => new(true);

    public static ActionResult Failure(string errorMessage, Exception? exception = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(errorMessage);
        return new ActionResult(false, errorMessage, exception);
    }
}
