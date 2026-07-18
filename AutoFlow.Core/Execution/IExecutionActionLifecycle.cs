using AutoFlow.Core.Automation.Models;

namespace AutoFlow.Core.Execution;

public interface IExecutionActionLifecycle
{
    Task BeforeActionAsync(
        AutomationAction action,
        AutomationExecutionContext context,
        CancellationToken cancellationToken);

    Task AfterActionAsync(
        AutomationAction action,
        AutomationExecutionContext context);
}

public sealed class NullExecutionActionLifecycle : IExecutionActionLifecycle
{
    public Task BeforeActionAsync(
        AutomationAction action,
        AutomationExecutionContext context,
        CancellationToken cancellationToken) => Task.CompletedTask;

    public Task AfterActionAsync(
        AutomationAction action,
        AutomationExecutionContext context) => Task.CompletedTask;
}
