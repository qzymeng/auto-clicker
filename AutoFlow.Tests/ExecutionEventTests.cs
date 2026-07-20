using AutoFlow.Core.Automation.Models;
using AutoFlow.Core.Execution;

namespace AutoFlow.Tests;

[TestClass]
public sealed class ExecutionEventTests
{
    [TestMethod]
    public async Task StartAsync_WithRetriesThenSuccess_RecordsOrderedActionEvents()
    {
        var observer = new CollectingExecutionObserver();
        var executor = new DelegateActionExecutor((_, call, _) => Task.FromResult(
            call < 3 ? ActionResult.Failure("暂时失败") : ActionResult.Success()));
        var action = new DelayAction
        {
            Name = "重试动作",
            FailurePolicy = new FailurePolicy
            {
                Mode = FailureMode.Retry,
                MaximumRetries = 2,
                RetryIntervalMs = 1
            }
        };
        var engine = CreateEngine(executor, observer: observer);

        var result = await engine.StartAsync(AutomationPresetValidatorTests.CreatePreset(action));

        Assert.IsTrue(result.Succeeded);
        CollectionAssert.AreEqual(
            new[]
            {
                ExecutionEventKind.TaskStarted,
                ExecutionEventKind.ActionStarted,
                ExecutionEventKind.ActionRetrying,
                ExecutionEventKind.ActionRetrying,
                ExecutionEventKind.ActionSucceeded,
                ExecutionEventKind.TaskCompleted
            },
            observer.Events.Select(item => item.Kind).ToArray());
        Assert.AreEqual(2, observer.Events.Single(
            item => item.Kind == ExecutionEventKind.ActionSucceeded).RetryCount);
    }

    [TestMethod]
    public async Task StartAsync_WithSkippedFailure_CapturesArtifactAndContinues()
    {
        var observer = new CollectingExecutionObserver();
        var artifacts = new CollectingFailureArtifactService();
        var executor = new DelegateActionExecutor((action, _, _) => Task.FromResult(
            action.Name == "失败动作"
                ? ActionResult.Failure("预期失败")
                : ActionResult.Success()));
        var failedAction = new DelayAction
        {
            Name = "失败动作",
            FailurePolicy = new FailurePolicy { Mode = FailureMode.SkipAction }
        };
        var engine = CreateEngine(executor, observer, artifacts);

        var result = await engine.StartAsync(AutomationPresetValidatorTests.CreatePreset(
            failedAction,
            new DelayAction { Name = "后续动作" }));

        Assert.IsTrue(result.Succeeded);
        Assert.HasCount(1, artifacts.Contexts);
        Assert.AreEqual(failedAction.Id, artifacts.Contexts[0].ActionId);
        Assert.AreEqual(1, artifacts.Contexts[0].ActionIndex);
        Assert.IsTrue(observer.Events.Any(item => item.Kind == ExecutionEventKind.ActionSkipped));
    }

    [TestMethod]
    public async Task Observer_WhenItThrows_DoesNotChangeExecutionResult()
    {
        var engine = CreateEngine(
            new DelegateActionExecutor(),
            observer: new ThrowingExecutionObserver());

        var result = await engine.StartAsync(AutomationPresetValidatorTests.CreatePreset(
            new DelayAction { Name = "安全动作" }));

        Assert.IsTrue(result.Succeeded);
    }

    [TestMethod]
    public async Task PauseAndResume_RecordsPauseDuration()
    {
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var observer = new CollectingExecutionObserver();
        var timeProvider = new ManualTimeProvider();
        var executor = new DelegateActionExecutor(async (_, _, token) =>
        {
            entered.TrySetResult();
            await release.Task.WaitAsync(token);
            return ActionResult.Success();
        });
        var engine = CreateEngine(executor, observer: observer, timeProvider: timeProvider);
        var execution = engine.StartAsync(AutomationPresetValidatorTests.CreatePreset(
            new DelayAction { Name = "动作" }));
        await entered.Task;

        engine.Pause();
        timeProvider.Advance(TimeSpan.FromSeconds(3));
        engine.Resume();
        release.TrySetResult();
        await execution;

        Assert.AreEqual(3000, observer.Events.Single(
            item => item.Kind == ExecutionEventKind.UserPauseEnded).DurationMs);
    }

    private static AutomationExecutionEngine CreateEngine(
        IActionExecutor executor,
        IExecutionObserver? observer = null,
        IExecutionFailureArtifactService? artifacts = null,
        TimeProvider? timeProvider = null) => new(
            new ActionExecutorRegistry([executor]),
            clock: new FakeExecutionClock(),
            random: new Random(42),
            observer: observer,
            failureArtifactService: artifacts,
            timeProvider: timeProvider);

    private sealed class CollectingExecutionObserver : IExecutionObserver
    {
        public List<ExecutionEvent> Events { get; } = [];

        public void Record(ExecutionEvent executionEvent) => Events.Add(executionEvent);
    }

    private sealed class ThrowingExecutionObserver : IExecutionObserver
    {
        public void Record(ExecutionEvent executionEvent) =>
            throw new InvalidOperationException("预期观察器异常");
    }

    private sealed class CollectingFailureArtifactService : IExecutionFailureArtifactService
    {
        public List<ExecutionFailureContext> Contexts { get; } = [];

        public ValueTask CaptureAsync(
            ExecutionFailureContext context,
            CancellationToken cancellationToken = default)
        {
            Contexts.Add(context);
            return ValueTask.CompletedTask;
        }
    }

    private sealed class ManualTimeProvider : TimeProvider
    {
        private DateTimeOffset _utcNow = new(2026, 7, 19, 0, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => _utcNow;

        public void Advance(TimeSpan duration) => _utcNow += duration;
    }
}
