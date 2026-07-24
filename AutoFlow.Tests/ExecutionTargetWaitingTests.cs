using AutoFlow.Core.Automation.Models;
using AutoFlow.Core.Execution;

namespace AutoFlow.Tests;

[TestClass]
public sealed class ExecutionTargetWaitingTests
{
    [TestMethod]
    public async Task StartAsync_WhenTargetInitiallyUnavailable_WaitsThenExecutesOnce()
    {
        var availability = new SequenceTargetAvailability(false, false, true);
        var executor = new DelegateActionExecutor();
        var observer = new CollectingObserver();
        var engine = CreateEngine(
            executor,
            availability,
            new FakeExecutionClock(),
            observer);
        var states = new System.Collections.Concurrent.ConcurrentBag<ExecutionState>();
        engine.SnapshotChanged += (_, snapshot) => states.Add(snapshot.State);

        var result = await engine.StartAsync(CreatePreset());

        Assert.IsTrue(result.Succeeded);
        Assert.AreEqual(1, executor.CallCount);
        Assert.AreEqual(1, result.ExecutedActionCount);
        CollectionAssert.Contains(states, ExecutionState.WaitingForTarget);
        CollectionAssert.Contains(
            observer.Events.Select(item => item.Kind).ToArray(),
            ExecutionEventKind.TargetWaitStarted);
        CollectionAssert.Contains(
            observer.Events.Select(item => item.Kind).ToArray(),
            ExecutionEventKind.TargetWaitEnded);
    }

    [TestMethod]
    public async Task StartAsync_WhenTargetDisappearsDuringAction_WaitsAndRetriesSameAction()
    {
        var executor = new DelegateActionExecutor((_, call, _) =>
        {
            if (call == 1)
            {
                throw new ExecutionTargetUnavailableException("目标窗口刚刚关闭。");
            }

            return Task.FromResult(ActionResult.Success());
        });
        var availability = new SequenceTargetAvailability(true, true);
        var clock = new FakeExecutionClock();
        var engine = CreateEngine(executor, availability, clock);

        var result = await engine.StartAsync(CreatePreset());

        Assert.IsTrue(result.Succeeded);
        Assert.AreEqual(2, executor.CallCount);
        Assert.AreEqual(1, result.ExecutedActionCount);
        Assert.AreEqual(0, result.FailedActionCount);
        CollectionAssert.Contains(clock.Delays, TimeSpan.FromMilliseconds(250));
    }

    [TestMethod]
    public async Task StopAsync_WhileWaitingForTarget_CompletesAsStopped()
    {
        var executor = new DelegateActionExecutor();
        var engine = CreateEngine(
            executor,
            new SequenceTargetAvailability(false),
            new SystemExecutionClock());

        var execution = engine.StartAsync(CreatePreset());
        await AsyncTest.WaitUntilAsync(() => engine.State == ExecutionState.WaitingForTarget);
        await engine.StopAsync();
        var result = await execution;

        Assert.IsTrue(result.WasStopped);
        Assert.AreEqual(0, executor.CallCount);
        Assert.AreEqual(0, result.ExecutedActionCount);
    }

    private static AutomationExecutionEngine CreateEngine(
        IActionExecutor executor,
        IExecutionTargetAvailabilityService availability,
        IExecutionClock clock,
        IExecutionObserver? observer = null) => new(
            new ActionExecutorRegistry([executor]),
            clock: clock,
            random: new Random(42),
            targetAvailabilityService: availability,
            observer: observer);

    private static AutomationPreset CreatePreset() =>
        AutomationPresetValidatorTests.CreatePreset(
            new DelayAction { Name = "等待目标测试动作" });

    private sealed class SequenceTargetAvailability(params bool[] values)
        : IExecutionTargetAvailabilityService
    {
        private int _index;

        public TargetAvailability Check(AutomationPreset preset, AutomationAction? action = null)
        {
            var index = Interlocked.Increment(ref _index) - 1;
            var isAvailable = values.Length > 0 && values[Math.Min(index, values.Length - 1)];
            return isAvailable
                ? TargetAvailability.Available
                : TargetAvailability.Unavailable("目标窗口不可用");
        }
    }

    private sealed class CollectingObserver : IExecutionObserver
    {
        public List<ExecutionEvent> Events { get; } = [];

        public void Record(ExecutionEvent executionEvent) => Events.Add(executionEvent);
    }
}
