namespace AutoFlow.Core.Automation.Models;

public sealed class FailurePolicy
{
    public FailureMode Mode { get; set; } = FailureMode.StopTask;

    public int MaximumRetries { get; set; } = 3;

    public int RetryIntervalMs { get; set; } = 1000;

    public RetryFailureBehavior AfterRetryFailure { get; set; } = RetryFailureBehavior.StopTask;
}
