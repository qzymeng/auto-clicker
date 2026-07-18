using AutoFlow.Core.Automation.Models;
using AutoFlow.Core.Execution;

namespace AutoFlow.Tests;

[TestClass]
public sealed class AutomationExecutionEngineTests
{
    [TestMethod]
    public async Task StartAsync_WithTaskAndGroupLoops_ExecutesExpectedCount()
    {
        var executor = new DelegateActionExecutor();
        var engine = CreateEngine(executor);
        var preset = AutomationPresetValidatorTests.CreatePreset(
            new DelayAction { Name = "任务动作" },
            new ActionGroup
            {
                Name = "分组",
                Loop = new LoopConfiguration { Mode = LoopMode.FixedCount, Count = 2 },
                Actions = [new DelayAction { Name = "分组动作" }]
            });
        preset.Loop = new LoopConfiguration { Mode = LoopMode.FixedCount, Count = 2 };

        var result = await engine.StartAsync(preset);

        Assert.IsTrue(result.Succeeded);
        Assert.AreEqual(6, executor.CallCount);
        Assert.AreEqual(6, result.ExecutedActionCount);
    }

    [TestMethod]
    public async Task StartAsync_WithDurationLoop_StopsAfterConfiguredDuration()
    {
        var clock = new FakeExecutionClock();
        var engine = CreateEngine(new DelayActionExecutor(), clock);
        var preset = AutomationPresetValidatorTests.CreatePreset(
            new DelayAction { Name = "推进时钟", DurationMs = 10 });
        preset.Loop = new LoopConfiguration { Mode = LoopMode.Duration, DurationMs = 25 };

        var result = await engine.StartAsync(preset);

        Assert.IsTrue(result.Succeeded);
        Assert.AreEqual(3, result.ExecutedActionCount);
    }

    [TestMethod]
    public async Task StartAsync_WithRetryPolicy_RetriesThenSucceeds()
    {
        var executor = new DelegateActionExecutor(
            (_, call, _) => Task.FromResult(
                call < 3 ? ActionResult.Failure("暂时失败") : ActionResult.Success()));
        var clock = new FakeExecutionClock();
        var engine = CreateEngine(executor, clock);
        var action = new DelayAction
        {
            Name = "重试动作",
            FailurePolicy = new FailurePolicy
            {
                Mode = FailureMode.Retry,
                MaximumRetries = 2,
                RetryIntervalMs = 25
            }
        };

        var result = await engine.StartAsync(AutomationPresetValidatorTests.CreatePreset(action));

        Assert.IsTrue(result.Succeeded);
        Assert.AreEqual(3, executor.CallCount);
        Assert.AreEqual(2, clock.Delays.Count(delay => delay == TimeSpan.FromMilliseconds(25)));
    }

    [TestMethod]
    public async Task StartAsync_WithSkipPolicy_ContinuesToNextAction()
    {
        var executor = new DelegateActionExecutor(
            (action, _, _) => Task.FromResult(
                action.Name == "失败动作" ? ActionResult.Failure("预期失败") : ActionResult.Success()));
        var engine = CreateEngine(executor);
        var preset = AutomationPresetValidatorTests.CreatePreset(
            new DelayAction
            {
                Name = "失败动作",
                FailurePolicy = new FailurePolicy { Mode = FailureMode.SkipAction }
            },
            new DelayAction { Name = "后续动作" });

        var result = await engine.StartAsync(preset);

        Assert.IsTrue(result.Succeeded);
        Assert.AreEqual(2, executor.CallCount);
        Assert.AreEqual(1, result.FailedActionCount);
    }

    [TestMethod]
    public async Task StartAsync_WithStopPolicy_ReturnsFailedResult()
    {
        var executor = new DelegateActionExecutor(
            (_, _, _) => Task.FromResult(ActionResult.Failure("永久失败")));
        var engine = CreateEngine(executor);

        var result = await engine.StartAsync(
            AutomationPresetValidatorTests.CreatePreset(new DelayAction { Name = "失败动作" }));

        Assert.AreEqual(ExecutionState.Failed, result.FinalState);
        Assert.AreEqual(1, result.FailedActionCount);
    }

    [TestMethod]
    public async Task Step_WhenStartedPaused_ExecutesExactlyOneActionPerPermit()
    {
        var executor = new DelegateActionExecutor();
        var engine = CreateEngine(executor);
        var preset = AutomationPresetValidatorTests.CreatePreset(
            new DelayAction { Name = "动作一" },
            new DelayAction { Name = "动作二" });

        var executionTask = engine.StartAsync(preset, new ExecutionRunOptions { StartPaused = true });
        await AsyncTest.WaitUntilAsync(() => engine.State == ExecutionState.Paused);

        engine.Step();
        await AsyncTest.WaitUntilAsync(
            () => executor.CallCount == 1 && engine.State == ExecutionState.Paused);
        Assert.AreEqual(1, executor.CallCount);

        engine.Step();
        var result = await executionTask;

        Assert.IsTrue(result.Succeeded);
        Assert.AreEqual(2, executor.CallCount);
    }

    [TestMethod]
    public async Task Pause_ThenResume_BlocksBeforeNextAction()
    {
        var firstCallEntered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseFirstCall = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var executor = new DelegateActionExecutor(async (_, call, token) =>
        {
            if (call == 1)
            {
                firstCallEntered.TrySetResult();
                await releaseFirstCall.Task.WaitAsync(token);
            }

            return ActionResult.Success();
        });
        var engine = CreateEngine(executor);
        var preset = AutomationPresetValidatorTests.CreatePreset(
            new DelayAction { Name = "动作一" },
            new DelayAction { Name = "动作二" });

        var executionTask = engine.StartAsync(preset);
        await firstCallEntered.Task;
        engine.Pause();
        releaseFirstCall.TrySetResult();
        await Task.Delay(100);

        Assert.AreEqual(1, executor.CallCount);
        Assert.AreEqual(ExecutionState.Paused, engine.State);

        engine.Resume();
        var result = await executionTask;
        Assert.IsTrue(result.Succeeded);
        Assert.AreEqual(2, executor.CallCount);
    }

    [TestMethod]
    public async Task StopAsync_WithInfiniteLoop_CompletesAsStopped()
    {
        var executor = new DelegateActionExecutor();
        var engine = CreateEngine(executor);
        var preset = AutomationPresetValidatorTests.CreatePreset(
            new DelayAction { Name = "循环动作" });
        preset.Loop = new LoopConfiguration { Mode = LoopMode.Infinite };

        var executionTask = engine.StartAsync(preset);
        await AsyncTest.WaitUntilAsync(() => executor.CallCount >= 5);
        await engine.StopAsync();
        var result = await executionTask;

        Assert.IsTrue(result.WasStopped);
        Assert.AreEqual(ExecutionState.Completed, result.FinalState);
    }

    [TestMethod]
    public async Task StartAsync_WhenAnotherTaskIsRunning_Throws()
    {
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var executor = new DelegateActionExecutor(async (_, _, token) =>
        {
            entered.TrySetResult();
            await release.Task.WaitAsync(token);
            return ActionResult.Success();
        });
        var engine = CreateEngine(executor);
        var preset = AutomationPresetValidatorTests.CreatePreset(
            new DelayAction { Name = "阻塞动作" });

        var firstTask = engine.StartAsync(preset);
        await entered.Task;

        Assert.ThrowsExactly<InvalidOperationException>(() => engine.StartAsync(preset));

        release.TrySetResult();
        await firstTask;
    }

    [TestMethod]
    public async Task StartAsync_WhenExecutionFinishes_InvokesExecutorCleanup()
    {
        var executor = new CleanupAwareExecutor();
        var engine = CreateEngine(executor);

        await engine.StartAsync(
            AutomationPresetValidatorTests.CreatePreset(new DelayAction { Name = "动作" }));

        Assert.AreEqual(1, executor.CleanupCount);
    }

    [TestMethod]
    public void StartAsync_WithUnconfirmedInfiniteGroupRisk_ThrowsValidationException()
    {
        var engine = CreateEngine(new DelegateActionExecutor());
        var preset = AutomationPresetValidatorTests.CreatePreset(
            new ActionGroup
            {
                Name = "无限分组",
                Loop = new LoopConfiguration { Mode = LoopMode.Infinite },
                Actions = [new DelayAction { Name = "循环动作" }]
            },
            new DelayAction { Name = "不可到达动作" });

        var exception = Assert.ThrowsExactly<AutomationValidationException>(
            () => engine.StartAsync(preset));

        var issue = exception.Issues.Single(
            item => item.Code == "infinite-group-blocks-following");
        Assert.AreEqual("infinite-group-blocks-following", issue.Code);
    }

    private static AutomationExecutionEngine CreateEngine(
        IActionExecutor executor,
        IExecutionClock? clock = null)
    {
        return new AutomationExecutionEngine(
            new ActionExecutorRegistry([executor]),
            clock: clock ?? new FakeExecutionClock(),
            random: new Random(42));
    }
}
