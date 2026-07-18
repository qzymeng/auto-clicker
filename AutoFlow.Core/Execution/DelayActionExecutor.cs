using AutoFlow.Core.Automation.Models;

namespace AutoFlow.Core.Execution;

public sealed class DelayActionExecutor : IActionExecutor
{
    private static readonly ActionType[] SupportedTypes = [ActionType.Delay];

    public IReadOnlyCollection<ActionType> SupportedActionTypes => SupportedTypes;

    public async Task<ActionResult> ExecuteAsync(
        AutomationAction action,
        AutomationExecutionContext context,
        CancellationToken cancellationToken)
    {
        if (action is not DelayAction delayAction)
        {
            return ActionResult.Failure("延迟执行器收到不兼容的动作模型。");
        }

        await context.DelayAsync(
            TimeSpan.FromMilliseconds(delayAction.DurationMs),
            cancellationToken).ConfigureAwait(false);
        return ActionResult.Success();
    }
}
