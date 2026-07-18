using AutoFlow.Core.Automation.Models;
using AutoFlow.Core.Execution;
using AutoFlow.Core.Input;

namespace AutoFlow.Windows.Execution;

public sealed class KeyboardActionExecutor : IActionExecutor, IExecutionCleanup
{
    private static readonly ActionType[] SupportedTypes =
        [ActionType.KeyboardKeyDown, ActionType.KeyboardKeyUp];
    private readonly IKeyboardInputService _keyboardInputService;
    private readonly object _sync = new();
    private readonly Dictionary<Guid, HashSet<VirtualKey>> _pressedKeys = [];

    public KeyboardActionExecutor(IKeyboardInputService keyboardInputService)
    {
        _keyboardInputService = keyboardInputService
            ?? throw new ArgumentNullException(nameof(keyboardInputService));
    }

    public IReadOnlyCollection<ActionType> SupportedActionTypes => SupportedTypes;

    public Task<ActionResult> ExecuteAsync(
        AutomationAction action,
        AutomationExecutionContext context,
        CancellationToken cancellationToken)
    {
        if (action is not KeyboardAction keyboardAction)
        {
            return Task.FromResult(ActionResult.Failure("键盘执行器收到不兼容的动作模型。"));
        }

        cancellationToken.ThrowIfCancellationRequested();

        if (keyboardAction.Operation == KeyboardOperation.KeyDown)
        {
            _keyboardInputService.KeyDown(keyboardAction.Key);

            lock (_sync)
            {
                GetPressedKeys(context.ExecutionId).Add(keyboardAction.Key);
            }
        }
        else
        {
            _keyboardInputService.KeyUp(keyboardAction.Key);

            lock (_sync)
            {
                if (_pressedKeys.TryGetValue(context.ExecutionId, out var keys))
                {
                    keys.Remove(keyboardAction.Key);
                }
            }
        }

        return Task.FromResult(ActionResult.Success());
    }

    public Task CleanupAsync(AutomationExecutionContext context)
    {
        VirtualKey[] keys;

        lock (_sync)
        {
            keys = _pressedKeys.Remove(context.ExecutionId, out var pressedKeys)
                ? [.. pressedKeys]
                : [];
        }

        List<Exception>? exceptions = null;

        foreach (var key in keys.Reverse())
        {
            try
            {
                _keyboardInputService.KeyUp(key);
            }
            catch (Exception exception)
            {
                exceptions ??= [];
                exceptions.Add(exception);
            }
        }

        return exceptions is null
            ? Task.CompletedTask
            : Task.FromException(new AggregateException("释放残留按键失败。", exceptions));
    }

    private HashSet<VirtualKey> GetPressedKeys(Guid executionId)
    {
        if (!_pressedKeys.TryGetValue(executionId, out var keys))
        {
            keys = [];
            _pressedKeys.Add(executionId, keys);
        }

        return keys;
    }
}
