using AutoFlow.Core.Automation.Models;
using AutoFlow.Core.Automation.Validation;
using AutoFlow.Core.Logging;

namespace AutoFlow.Core.Execution;

public sealed class AutomationExecutionEngine
{
    private static readonly TimeSpan PausePollingInterval = TimeSpan.FromMilliseconds(50);
    private static readonly TimeSpan TargetPollingInterval = TimeSpan.FromMilliseconds(250);
    private readonly object _sync = new();
    private readonly ActionExecutorRegistry _executorRegistry;
    private readonly AutomationPresetValidator _validator;
    private readonly IExecutionClock _clock;
    private readonly Random _random;
    private readonly IAutoFlowLogger? _logger;
    private readonly IExecutionTargetAvailabilityService _targetAvailabilityService;
    private readonly IExecutionActionLifecycle _actionLifecycle;
    private readonly IExecutionObserver _observer;
    private readonly IExecutionFailureArtifactService _failureArtifactService;
    private readonly TimeProvider _timeProvider;
    private readonly ExecutionGate _gate = new();
    private CancellationTokenSource? _executionCancellation;
    private Task<ExecutionResult>? _activeTask;
    private AutomationExecutionContext? _context;
    private ExecutionState _state = ExecutionState.Idle;
    private int _totalActionCount;
    private int _executedActionCount;
    private int _failedActionCount;
    private string? _statusMessage;
    private DateTimeOffset? _userPauseStartedAt;
    private DateTimeOffset? _targetWaitStartedAt;

    public AutomationExecutionEngine(
        ActionExecutorRegistry executorRegistry,
        AutomationPresetValidator? validator = null,
        IExecutionClock? clock = null,
        Random? random = null,
        IAutoFlowLogger? logger = null,
        IExecutionTargetAvailabilityService? targetAvailabilityService = null,
        IExecutionActionLifecycle? actionLifecycle = null,
        IExecutionObserver? observer = null,
        IExecutionFailureArtifactService? failureArtifactService = null,
        TimeProvider? timeProvider = null)
    {
        _executorRegistry = executorRegistry
            ?? throw new ArgumentNullException(nameof(executorRegistry));
        _validator = validator ?? new AutomationPresetValidator();
        _clock = clock ?? new SystemExecutionClock();
        _random = random ?? Random.Shared;
        _logger = logger;
        _targetAvailabilityService = targetAvailabilityService
            ?? new AlwaysAvailableExecutionTargetService();
        _actionLifecycle = actionLifecycle ?? new NullExecutionActionLifecycle();
        _observer = observer ?? new NullExecutionObserver();
        _failureArtifactService = failureArtifactService
            ?? new NullExecutionFailureArtifactService();
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public event EventHandler<ExecutionSnapshot>? SnapshotChanged;

    public ExecutionState State
    {
        get
        {
            lock (_sync)
            {
                return _state;
            }
        }
    }

    public ExecutionSnapshot Snapshot
    {
        get
        {
            lock (_sync)
            {
                return CreateSnapshotUnsafe();
            }
        }
    }

    public Task<ExecutionResult> StartAsync(
        AutomationPreset preset,
        ExecutionRunOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(preset);
        options ??= new ExecutionRunOptions();

        var validationResult = _validator.Validate(preset);
        var blockingIssues = validationResult.Issues
            .Where(issue => issue.Severity == ValidationSeverity.Error)
            .ToList();
        var infiniteLoopWarnings = validationResult.Issues
            .Where(issue => issue.Code == AutomationPresetValidator.InfiniteGroupBlocksFollowingCode)
            .ToList();

        if (infiniteLoopWarnings.Count > 0 && !options.ConfirmInfiniteGroupWithFollowingActions)
        {
            blockingIssues.AddRange(infiniteLoopWarnings);
        }

        if (blockingIssues.Count > 0)
        {
            throw new AutomationValidationException(blockingIssues);
        }

        Task<ExecutionResult> task;

        lock (_sync)
        {
            if (_activeTask is { IsCompleted: false })
            {
                throw new InvalidOperationException("已有自动化任务正在运行。");
            }

            _executionCancellation?.Dispose();
            _executionCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            _gate.Reset(options.StartPaused);
            _totalActionCount = CountLeafActions(preset.Actions);
            _executedActionCount = 0;
            _failedActionCount = 0;
            _statusMessage = null;
            _userPauseStartedAt = null;
            _targetWaitStartedAt = null;
            _state = ExecutionState.Starting;

            AutomationExecutionContext? context = null;
            context = new AutomationExecutionContext(
                preset,
                (duration, token) => DelayWithPauseAsync(context!, duration, token),
                options.ExecutionId);
            context.State = ExecutionState.Starting;
            _context = context;

            task = RunAsync(context, options, _executionCancellation.Token);
            _activeTask = task;
        }

        PublishSnapshot();
        return task;
    }

    public void Pause()
    {
        lock (_sync)
        {
            if (_state != ExecutionState.Running)
            {
                throw new InvalidOperationException("只有正在运行的任务可以暂停。");
            }

            _gate.Pause();
            SetStateUnsafe(ExecutionState.Paused);
            _userPauseStartedAt = _timeProvider.GetUtcNow();
        }

        RecordEvent(ExecutionEventKind.UserPauseStarted);
        PublishSnapshot();
    }

    public void Resume()
    {
        lock (_sync)
        {
            if (_state != ExecutionState.Paused)
            {
                throw new InvalidOperationException("只有暂停的任务可以继续。");
            }

            _gate.Resume();
            SetStateUnsafe(ExecutionState.Running);
        }

        RecordPauseEnded();
        PublishSnapshot();
    }

    public void Step()
    {
        lock (_sync)
        {
            if (_state != ExecutionState.Paused)
            {
                throw new InvalidOperationException("只有暂停的任务可以单步执行。");
            }

            _gate.Step();
        }
    }

    public async Task StopAsync()
    {
        Task<ExecutionResult>? activeTask;

        lock (_sync)
        {
            activeTask = _activeTask;

            if (activeTask is null || activeTask.IsCompleted)
            {
                return;
            }

            SetStateUnsafe(ExecutionState.Stopping);
            _gate.Resume();
            _executionCancellation?.Cancel();
        }

        PublishSnapshot();
        await activeTask.ConfigureAwait(false);
    }

    private async Task<ExecutionResult> RunAsync(
        AutomationExecutionContext context,
        ExecutionRunOptions options,
        CancellationToken cancellationToken)
    {
        await Task.Yield();

        try
        {
            SetState(options.StartPaused ? ExecutionState.Paused : ExecutionState.Running);
            if (options.StartPaused)
            {
                _userPauseStartedAt = _timeProvider.GetUtcNow();
                RecordEvent(ExecutionEventKind.UserPauseStarted);
            }

            RecordEvent(ExecutionEventKind.TaskStarted);
            Log(LogLevel.Information, "execution.started", $"任务 {context.Preset.Name} 已开始。");

            await ExecuteLoopAsync(
                context.Preset.Actions,
                context.Preset.Loop,
                context,
                cancellationToken).ConfigureAwait(false);

            SetState(ExecutionState.Completed);
            RecordEvent(ExecutionEventKind.TaskCompleted);
            Log(LogLevel.Information, "execution.completed", $"任务 {context.Preset.Name} 已完成。");
            return CreateResult(context, ExecutionState.Completed, wasStopped: false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            SetState(ExecutionState.Completed);
            RecordEvent(ExecutionEventKind.TaskStopped);
            Log(LogLevel.Information, "execution.stopped", $"任务 {context.Preset.Name} 已停止。");
            return CreateResult(context, ExecutionState.Completed, wasStopped: true);
        }
        catch (ActionExecutionFailedException exception)
        {
            SetState(ExecutionState.Failed);
            RecordEvent(ExecutionEventKind.TaskFailed, message: exception.Message);
            Log(LogLevel.Error, "execution.failed", exception.Message, exception);
            return CreateResult(
                context,
                ExecutionState.Failed,
                wasStopped: false,
                exception.Message,
                exception);
        }
        catch (Exception exception)
        {
            SetState(ExecutionState.Failed);
            RecordEvent(ExecutionEventKind.TaskFailed, message: exception.Message);
            Log(LogLevel.Critical, "execution.crashed", exception.Message, exception);
            return CreateResult(
                context,
                ExecutionState.Failed,
                wasStopped: false,
                exception.Message,
                exception);
        }
        finally
        {
            try
            {
                await _executorRegistry.CleanupAsync(context).ConfigureAwait(false);
            }
            catch (Exception exception)
            {
                Log(LogLevel.Critical, "execution.cleanup-failed", exception.Message, exception);
            }

            context.Stopwatch.Stop();
            context.IsStepExecution = false;
            PublishSnapshot();
        }
    }

    private async Task ExecuteLoopAsync(
        IReadOnlyList<AutomationAction> actions,
        LoopConfiguration loop,
        AutomationExecutionContext context,
        CancellationToken cancellationToken)
    {
        var loopStartedAt = _clock.GetTimestamp();

        for (var loopIndex = 0;
             ShouldContinueLoop(loop, loopIndex, loopStartedAt);
             loopIndex++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            context.CurrentLoopIndex = loopIndex + 1;
            PublishSnapshot();

            await ExecuteSequenceAsync(actions, context, cancellationToken).ConfigureAwait(false);
            await Task.Yield();
        }
    }

    private async Task ExecuteSequenceAsync(
        IReadOnlyList<AutomationAction> actions,
        AutomationExecutionContext context,
        CancellationToken cancellationToken)
    {
        foreach (var action in actions)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!action.IsEnabled)
            {
                continue;
            }

            if (action is ActionGroup group)
            {
                await ExecuteGroupAsync(group, context, cancellationToken).ConfigureAwait(false);
            }
            else
            {
                await ExecuteLeafActionAsync(action, context, cancellationToken).ConfigureAwait(false);
            }
        }
    }

    private async Task ExecuteGroupAsync(
        ActionGroup group,
        AutomationExecutionContext context,
        CancellationToken cancellationToken)
    {
        await ExecuteWaitAsync(group.BeforeWait, pauseAware: false, context, cancellationToken)
            .ConfigureAwait(false);
        await ExecuteLoopAsync(group.Actions, group.Loop, context, cancellationToken)
            .ConfigureAwait(false);
        await ExecuteWaitAsync(group.AfterWait, pauseAware: false, context, cancellationToken)
            .ConfigureAwait(false);
    }

    private async Task ExecuteLeafActionAsync(
        AutomationAction action,
        AutomationExecutionContext context,
        CancellationToken cancellationToken)
    {
        var gatePass = await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        context.IsStepExecution = gatePass.IsStep;

        if (gatePass.IsStep)
        {
            SetState(ExecutionState.Running);
        }

        context.CurrentActionIndex = _executedActionCount + 1;
        context.CurrentActionName = action.Name;
        RecordEvent(ExecutionEventKind.ActionStarted, action);
        PublishSnapshot();

        try
        {
            await WaitForTargetAsync(context, action, cancellationToken, forceInitialDelay: false)
                .ConfigureAwait(false);
            await _actionLifecycle.BeforeActionAsync(action, context, cancellationToken)
                .ConfigureAwait(false);
            await ExecuteWaitAsync(action.BeforeWait, pauseAware: true, context, cancellationToken)
                .ConfigureAwait(false);

            _executedActionCount++;
            await ExecuteWithFailurePolicyAsync(action, context, cancellationToken)
                .ConfigureAwait(false);

            await ExecuteWaitAsync(action.AfterWait, pauseAware: true, context, cancellationToken)
                .ConfigureAwait(false);
        }
        finally
        {
            await _actionLifecycle.AfterActionAsync(action, context).ConfigureAwait(false);
            context.IsStepExecution = false;
            PublishSnapshot();

            if (gatePass.IsStep && State is not ExecutionState.Failed and not ExecutionState.Stopping)
            {
                SetState(ExecutionState.Paused);
            }
        }
    }

    private async Task ExecuteWithFailurePolicyAsync(
        AutomationAction action,
        AutomationExecutionContext context,
        CancellationToken cancellationToken)
    {
        var retryCount = 0;

        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            ActionResult result;

            try
            {
                var executor = _executorRegistry.GetExecutor(action.Type);
                result = await executor.ExecuteAsync(action, context, cancellationToken)
                    .ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (ExecutionTargetUnavailableException exception)
            {
                await WaitForTargetAsync(
                    context,
                    action,
                    cancellationToken,
                    forceInitialDelay: true,
                    exception.Message).ConfigureAwait(false);
                continue;
            }
            catch (Exception exception)
            {
                result = ActionResult.Failure(exception.Message, exception);
            }

            if (result.Succeeded)
            {
                RecordEvent(ExecutionEventKind.ActionSucceeded, action, retryCount);
                Log(LogLevel.Debug, "action.completed", $"动作 {action.Name} 已完成。");
                return;
            }

            if (action.FailurePolicy.Mode == FailureMode.Retry &&
                retryCount < action.FailurePolicy.MaximumRetries)
            {
                retryCount++;
                RecordEvent(
                    ExecutionEventKind.ActionRetrying,
                    action,
                    retryCount,
                    result.ErrorMessage);
                Log(
                    LogLevel.Warning,
                    "action.retry",
                    $"动作 {action.Name} 失败，准备第 {retryCount} 次重试：{result.ErrorMessage}",
                    result.Exception);
                await context.DelayAsync(
                    TimeSpan.FromMilliseconds(action.FailurePolicy.RetryIntervalMs),
                    cancellationToken).ConfigureAwait(false);
                continue;
            }

            _failedActionCount++;
            var shouldSkip = action.FailurePolicy.Mode == FailureMode.SkipAction ||
                (action.FailurePolicy.Mode == FailureMode.Retry &&
                 action.FailurePolicy.AfterRetryFailure == RetryFailureBehavior.SkipAction);

            if (shouldSkip)
            {
                RecordEvent(
                    ExecutionEventKind.ActionSkipped,
                    action,
                    retryCount,
                    result.ErrorMessage);
                await CaptureFailureArtifactAsync(
                    action,
                    context,
                    retryCount,
                    result.ErrorMessage,
                    cancellationToken).ConfigureAwait(false);
                Log(
                    LogLevel.Warning,
                    "action.skipped",
                    $"动作 {action.Name} 失败并已跳过：{result.ErrorMessage}",
                    result.Exception);
                return;
            }

            RecordEvent(
                ExecutionEventKind.ActionFailed,
                action,
                retryCount,
                result.ErrorMessage);
            await CaptureFailureArtifactAsync(
                action,
                context,
                retryCount,
                result.ErrorMessage,
                cancellationToken).ConfigureAwait(false);
            throw new ActionExecutionFailedException(action, result);
        }
    }

    private async Task WaitForTargetAsync(
        AutomationExecutionContext context,
        AutomationAction action,
        CancellationToken cancellationToken,
        bool forceInitialDelay,
        string? initialReason = null)
    {
        var availability = forceInitialDelay
            ? TargetAvailability.Unavailable(initialReason ?? "目标窗口暂时不可用。")
            : _targetAvailabilityService.Check(context.Preset, action);

        while (!availability.IsAvailable)
        {
            SetWaitingState(availability.Reason);
            await _clock.DelayAsync(TargetPollingInterval, cancellationToken)
                .ConfigureAwait(false);
            availability = _targetAvailabilityService.Check(context.Preset, action);
        }

        if (State == ExecutionState.WaitingForTarget)
        {
            var durationMs = _targetWaitStartedAt is { } startedAt
                ? (long)Math.Max(0, (_timeProvider.GetUtcNow() - startedAt).TotalMilliseconds)
                : 0;
            lock (_sync)
            {
                _statusMessage = null;
                _targetWaitStartedAt = null;
                SetStateUnsafe(ExecutionState.Running);
            }

            RecordEvent(ExecutionEventKind.TargetWaitEnded, durationMs: durationMs);
            PublishSnapshot();
        }
    }

    private void SetWaitingState(string? reason)
    {
        var startedWaiting = false;
        lock (_sync)
        {
            if (_state != ExecutionState.WaitingForTarget)
            {
                _targetWaitStartedAt = _timeProvider.GetUtcNow();
                startedWaiting = true;
            }

            _statusMessage = reason;
            SetStateUnsafe(ExecutionState.WaitingForTarget);
        }

        if (startedWaiting)
        {
            RecordEvent(ExecutionEventKind.TargetWaitStarted, message: reason);
        }

        PublishSnapshot();
    }

    private async ValueTask CaptureFailureArtifactAsync(
        AutomationAction action,
        AutomationExecutionContext context,
        int retryCount,
        string? errorMessage,
        CancellationToken cancellationToken)
    {
        try
        {
            await _failureArtifactService.CaptureAsync(
                new ExecutionFailureContext(
                    context.ExecutionId,
                    context.Preset.Id,
                    context.Preset.Name,
                    action.Id,
                    context.CurrentActionIndex,
                    action.Name,
                    action.Type,
                    retryCount,
                    errorMessage),
                cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            Log(LogLevel.Warning, "execution.failure-artifact-failed", exception.Message, exception);
        }
    }

    private void RecordPauseEnded()
    {
        var startedAt = _userPauseStartedAt;
        _userPauseStartedAt = null;
        var durationMs = startedAt is null
            ? 0
            : (long)Math.Max(0, (_timeProvider.GetUtcNow() - startedAt.Value).TotalMilliseconds);
        RecordEvent(ExecutionEventKind.UserPauseEnded, durationMs: durationMs);
    }

    private void RecordEvent(
        ExecutionEventKind kind,
        AutomationAction? action = null,
        int retryCount = 0,
        string? message = null,
        long? durationMs = null)
    {
        var context = _context;
        if (context is null)
        {
            return;
        }

        try
        {
            _observer.Record(new ExecutionEvent(
                _timeProvider.GetUtcNow(),
                kind,
                context.ExecutionId,
                context.Preset.Id,
                context.Preset.Name,
                action?.Id,
                action is null ? null : context.CurrentActionIndex,
                action?.Name,
                action?.Type,
                retryCount,
                durationMs,
                message,
                context.CurrentLoopIndex));
        }
        catch (Exception exception)
        {
            Log(LogLevel.Warning, "execution.observer-failed", exception.Message, exception);
        }
    }

    private async Task ExecuteWaitAsync(
        WaitConfiguration wait,
        bool pauseAware,
        AutomationExecutionContext context,
        CancellationToken cancellationToken)
    {
        var durationMs = wait.Mode switch
        {
            WaitMode.None => 0,
            WaitMode.Fixed => wait.DurationMs,
            WaitMode.Random when wait.MinimumMs == wait.MaximumMs => wait.MinimumMs,
            WaitMode.Random => _random.Next(wait.MinimumMs, wait.MaximumMs + 1),
            _ => throw new InvalidOperationException($"不支持的等待模式：{wait.Mode}。")
        };

        if (durationMs <= 0)
        {
            return;
        }

        if (pauseAware)
        {
            await context.DelayAsync(TimeSpan.FromMilliseconds(durationMs), cancellationToken)
                .ConfigureAwait(false);
        }
        else
        {
            await _clock.DelayAsync(TimeSpan.FromMilliseconds(durationMs), cancellationToken)
                .ConfigureAwait(false);
        }
    }

    private async Task DelayWithPauseAsync(
        AutomationExecutionContext context,
        TimeSpan duration,
        CancellationToken cancellationToken)
    {
        if (duration <= TimeSpan.Zero)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return;
        }

        var remaining = duration;

        while (remaining > TimeSpan.Zero)
        {
            if (!context.IsStepExecution)
            {
                var pass = await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);

                if (pass.IsStep)
                {
                    context.IsStepExecution = true;
                    SetState(ExecutionState.Running);
                }
                else if (State == ExecutionState.Paused)
                {
                    SetState(ExecutionState.Running);
                }
            }

            var slice = remaining < PausePollingInterval ? remaining : PausePollingInterval;
            await _clock.DelayAsync(slice, cancellationToken).ConfigureAwait(false);
            remaining -= slice;
        }
    }

    private bool ShouldContinueLoop(LoopConfiguration loop, int loopIndex, long startedAt)
    {
        return loop.Mode switch
        {
            LoopMode.Once => loopIndex < 1,
            LoopMode.FixedCount => loopIndex < loop.Count,
            LoopMode.Infinite => true,
            LoopMode.Duration => loopIndex == 0 ||
                _clock.GetElapsedTime(startedAt) < TimeSpan.FromMilliseconds(loop.DurationMs),
            _ => throw new InvalidOperationException($"不支持的循环模式：{loop.Mode}。")
        };
    }

    private static int CountLeafActions(IReadOnlyList<AutomationAction> actions)
    {
        return actions.Sum(action => action is ActionGroup group ? group.Actions.Count : 1);
    }

    private ExecutionResult CreateResult(
        AutomationExecutionContext context,
        ExecutionState state,
        bool wasStopped,
        string? errorMessage = null,
        Exception? exception = null)
    {
        return new ExecutionResult(
            context.ExecutionId,
            state,
            wasStopped,
            _executedActionCount,
            _failedActionCount,
            context.Stopwatch.Elapsed,
            errorMessage,
            exception);
    }

    private void SetState(ExecutionState state)
    {
        lock (_sync)
        {
            SetStateUnsafe(state);
        }

        PublishSnapshot();
    }

    private void SetStateUnsafe(ExecutionState state)
    {
        _state = state;

        if (_context is not null)
        {
            _context.State = state;
        }
    }

    private ExecutionSnapshot CreateSnapshotUnsafe()
    {
        return new ExecutionSnapshot(
            _context?.ExecutionId,
            _state,
            _context?.CurrentActionIndex ?? 0,
            _totalActionCount,
            _context?.CurrentLoopIndex ?? 0,
            _context?.CurrentActionName,
            _context?.Stopwatch.Elapsed ?? TimeSpan.Zero,
            _statusMessage);
    }

    private void PublishSnapshot()
    {
        var handler = SnapshotChanged;

        if (handler is null)
        {
            return;
        }

        ExecutionSnapshot snapshot;

        lock (_sync)
        {
            snapshot = CreateSnapshotUnsafe();
        }

        handler(this, snapshot);
    }

    private void Log(LogLevel level, string eventId, string message, Exception? exception = null)
    {
        _logger?.Log(level, eventId, message, exception);
    }

    private sealed class ActionExecutionFailedException : Exception
    {
        public ActionExecutionFailedException(AutomationAction action, ActionResult result)
            : base($"动作 {action.Name} 执行失败：{result.ErrorMessage}", result.Exception)
        {
        }
    }
}
