namespace AutoFlow.Core.Execution;

public interface IExecutionCleanup
{
    Task CleanupAsync(AutomationExecutionContext context);
}
