using AutoFlow.Core.Automation.Models;

namespace AutoFlow.Core.Execution;

public interface IActionExecutor
{
    IReadOnlyCollection<ActionType> SupportedActionTypes { get; }

    Task<ActionResult> ExecuteAsync(
        AutomationAction action,
        AutomationExecutionContext context,
        CancellationToken cancellationToken);
}
