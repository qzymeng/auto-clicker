using AutoFlow.Core.Automation.Models;
using AutoFlow.Core.Execution;

namespace AutoFlow.Tests;

internal sealed class DelegateActionExecutor : IActionExecutor
{
    private readonly Func<AutomationAction, int, CancellationToken, Task<ActionResult>> _executeAsync;
    private int _callCount;

    public DelegateActionExecutor(
        Func<AutomationAction, int, CancellationToken, Task<ActionResult>>? executeAsync = null)
    {
        _executeAsync = executeAsync ?? ((_, _, _) => Task.FromResult(ActionResult.Success()));
    }

    public IReadOnlyCollection<ActionType> SupportedActionTypes { get; } = [ActionType.Delay];

    public int CallCount => Volatile.Read(ref _callCount);

    public Task<ActionResult> ExecuteAsync(
        AutomationAction action,
        AutomationExecutionContext context,
        CancellationToken cancellationToken)
    {
        var callNumber = Interlocked.Increment(ref _callCount);
        return _executeAsync(action, callNumber, cancellationToken);
    }
}

internal sealed class FakeExecutionClock : IExecutionClock
{
    private long _elapsedTicks;

    public List<TimeSpan> Delays { get; } = [];

    public long GetTimestamp() => Interlocked.Read(ref _elapsedTicks);

    public TimeSpan GetElapsedTime(long startingTimestamp)
    {
        return TimeSpan.FromTicks(GetTimestamp() - startingTimestamp);
    }

    public Task DelayAsync(TimeSpan duration, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        lock (Delays)
        {
            Delays.Add(duration);
        }

        Interlocked.Add(ref _elapsedTicks, duration.Ticks);
        return Task.CompletedTask;
    }
}

internal sealed class CleanupAwareExecutor : IActionExecutor, IExecutionCleanup
{
    public IReadOnlyCollection<ActionType> SupportedActionTypes { get; } = [ActionType.Delay];

    public int CleanupCount { get; private set; }

    public Task<ActionResult> ExecuteAsync(
        AutomationAction action,
        AutomationExecutionContext context,
        CancellationToken cancellationToken)
    {
        return Task.FromResult(ActionResult.Success());
    }

    public Task CleanupAsync(AutomationExecutionContext context)
    {
        CleanupCount++;
        return Task.CompletedTask;
    }
}

internal static class AsyncTest
{
    public static async Task WaitUntilAsync(Func<bool> condition, int timeoutMs = 3000)
    {
        var startedAt = DateTime.UtcNow;

        while (!condition())
        {
            if ((DateTime.UtcNow - startedAt).TotalMilliseconds > timeoutMs)
            {
                Assert.Fail("等待异步条件超时。");
            }

            await Task.Delay(10);
        }
    }
}
