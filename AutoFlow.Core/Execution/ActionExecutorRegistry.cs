using AutoFlow.Core.Automation.Models;

namespace AutoFlow.Core.Execution;

public sealed class ActionExecutorRegistry
{
    private readonly IReadOnlyDictionary<ActionType, IActionExecutor> _executors;
    private readonly IReadOnlyList<IExecutionCleanup> _cleanupHandlers;

    public ActionExecutorRegistry(IEnumerable<IActionExecutor> executors)
    {
        ArgumentNullException.ThrowIfNull(executors);
        var map = new Dictionary<ActionType, IActionExecutor>();

        foreach (var executor in executors)
        {
            ArgumentNullException.ThrowIfNull(executor);

            foreach (var actionType in executor.SupportedActionTypes)
            {
                if (actionType == ActionType.ActionGroup)
                {
                    throw new ArgumentException("ActionGroup 是结构节点，不能注册普通执行器。", nameof(executors));
                }

                if (!map.TryAdd(actionType, executor))
                {
                    throw new ArgumentException($"动作类型 {actionType} 注册了多个执行器。", nameof(executors));
                }
            }
        }

        _executors = map;
        _cleanupHandlers = map.Values
            .Distinct()
            .OfType<IExecutionCleanup>()
            .ToList();
    }

    public IActionExecutor GetExecutor(ActionType actionType)
    {
        return _executors.TryGetValue(actionType, out var executor)
            ? executor
            : throw new InvalidOperationException($"动作类型 {actionType} 没有已注册的执行器。");
    }

    public async Task CleanupAsync(AutomationExecutionContext context)
    {
        List<Exception>? exceptions = null;

        foreach (var handler in _cleanupHandlers)
        {
            try
            {
                await handler.CleanupAsync(context).ConfigureAwait(false);
            }
            catch (Exception exception)
            {
                exceptions ??= [];
                exceptions.Add(exception);
            }
        }

        if (exceptions is not null)
        {
            throw new AggregateException("一个或多个执行器清理失败。", exceptions);
        }
    }
}
