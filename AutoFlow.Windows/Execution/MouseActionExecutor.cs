using AutoFlow.Core.Automation.Models;
using AutoFlow.Core.Execution;
using AutoFlow.Core.Input;

namespace AutoFlow.Windows.Execution;

public sealed class MouseActionExecutor : IActionExecutor, IExecutionCleanup
{
    private static readonly ActionType[] SupportedTypes =
    [
        ActionType.MouseMove,
        ActionType.MouseClick,
        ActionType.MouseButtonDown,
        ActionType.MouseButtonUp,
        ActionType.MouseDrag,
        ActionType.MouseWheel
    ];

    private readonly IMouseInputService _mouseInputService;
    private readonly ITargetPositionResolver _targetPositionResolver;
    private readonly object _sync = new();
    private readonly Dictionary<Guid, HashSet<AutomationMouseButton>> _pressedButtons = [];

    public MouseActionExecutor(
        IMouseInputService mouseInputService,
        ITargetPositionResolver targetPositionResolver)
    {
        _mouseInputService = mouseInputService
            ?? throw new ArgumentNullException(nameof(mouseInputService));
        _targetPositionResolver = targetPositionResolver
            ?? throw new ArgumentNullException(nameof(targetPositionResolver));
    }

    public IReadOnlyCollection<ActionType> SupportedActionTypes => SupportedTypes;

    public async Task<ActionResult> ExecuteAsync(
        AutomationAction action,
        AutomationExecutionContext context,
        CancellationToken cancellationToken)
    {
        if (action is not MouseAction mouseAction)
        {
            return ActionResult.Failure("鼠标执行器收到不兼容的动作模型。");
        }

        cancellationToken.ThrowIfCancellationRequested();

        switch (mouseAction.Operation)
        {
            case MouseOperation.Move:
                MoveToRequiredTarget(mouseAction.Target);
                break;
            case MouseOperation.Click:
                MoveToRequiredTarget(mouseAction.Target);
                _mouseInputService.Click(mouseAction.Button, mouseAction.ClickCount);
                break;
            case MouseOperation.ButtonDown:
                MoveToOptionalTarget(mouseAction.Target);
                _mouseInputService.ButtonDown(mouseAction.Button);
                TrackButtonDown(context.ExecutionId, mouseAction.Button);
                break;
            case MouseOperation.ButtonUp:
                MoveToOptionalTarget(mouseAction.Target);
                _mouseInputService.ButtonUp(mouseAction.Button);
                TrackButtonUp(context.ExecutionId, mouseAction.Button);
                break;
            case MouseOperation.Drag:
                await ExecuteDragAsync(mouseAction, context, cancellationToken).ConfigureAwait(false);
                break;
            case MouseOperation.Wheel:
                MoveToOptionalTarget(mouseAction.Target);
                _mouseInputService.ScrollVertical(mouseAction.WheelDelta);
                break;
            default:
                return ActionResult.Failure($"不支持的鼠标操作：{mouseAction.Operation}。");
        }

        return ActionResult.Success();
    }

    public Task CleanupAsync(AutomationExecutionContext context)
    {
        AutomationMouseButton[] buttons;

        lock (_sync)
        {
            buttons = _pressedButtons.Remove(context.ExecutionId, out var pressedButtons)
                ? [.. pressedButtons]
                : [];
        }

        List<Exception>? exceptions = null;

        foreach (var button in buttons)
        {
            try
            {
                _mouseInputService.ButtonUp(button);
            }
            catch (Exception exception)
            {
                exceptions ??= [];
                exceptions.Add(exception);
            }
        }

        return exceptions is null
            ? Task.CompletedTask
            : Task.FromException(new AggregateException("释放残留鼠标按钮失败。", exceptions));
    }

    private async Task ExecuteDragAsync(
        MouseAction action,
        AutomationExecutionContext context,
        CancellationToken cancellationToken)
    {
        MoveToRequiredTarget(action.Target);
        var buttonIsDown = false;

        try
        {
            _mouseInputService.ButtonDown(action.Button);
            buttonIsDown = true;

            if (action.DragDurationMs > 0)
            {
                await context.DelayAsync(
                    TimeSpan.FromMilliseconds(action.DragDurationMs),
                    cancellationToken).ConfigureAwait(false);
            }

            cancellationToken.ThrowIfCancellationRequested();
            MoveToRequiredTarget(action.EndTarget);
        }
        finally
        {
            if (buttonIsDown)
            {
                _mouseInputService.ButtonUp(action.Button);
            }
        }
    }

    private void MoveToRequiredTarget(TargetPosition? target)
    {
        if (target is null)
        {
            throw new InvalidOperationException("鼠标动作缺少目标位置。");
        }

        _mouseInputService.MoveTo(_targetPositionResolver.Resolve(target));
    }

    private void MoveToOptionalTarget(TargetPosition? target)
    {
        if (target is not null)
        {
            _mouseInputService.MoveTo(_targetPositionResolver.Resolve(target));
        }
    }

    private void TrackButtonDown(Guid executionId, AutomationMouseButton button)
    {
        lock (_sync)
        {
            if (!_pressedButtons.TryGetValue(executionId, out var buttons))
            {
                buttons = [];
                _pressedButtons.Add(executionId, buttons);
            }

            buttons.Add(button);
        }
    }

    private void TrackButtonUp(Guid executionId, AutomationMouseButton button)
    {
        lock (_sync)
        {
            if (_pressedButtons.TryGetValue(executionId, out var buttons))
            {
                buttons.Remove(button);
            }
        }
    }
}
