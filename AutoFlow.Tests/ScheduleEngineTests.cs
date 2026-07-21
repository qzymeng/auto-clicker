using AutoFlow.Core.Scheduling;
using AutoFlow.Storage.Scheduling;

namespace AutoFlow.Tests;

[TestClass]
public sealed class ScheduleEngineTests
{
    private string _directory = null!;

    [TestInitialize]
    public void Setup()
    {
        _directory = Path.Combine(Path.GetTempPath(), $"AutoFlow_EngineTest_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_directory);
    }

    [TestCleanup]
    public void Cleanup()
    {
        try { Directory.Delete(_directory, recursive: true); }
        catch { }
    }

    [TestMethod]
    public async Task Engine_WhenDueScheduleExists_CallsRunner()
    {
        var repo = new JsonScheduleRepository(Path.Combine(_directory, "schedules.json"));
        var runner = new FakeScheduleRunner();
        var timeProvider = new FakeTimeProvider(DateTimeOffset.UtcNow);
        var engine = new ScheduleEngine(repo, runner, timeProvider: timeProvider);

        var schedule = new ScheduleConfiguration
        {
            PresetId = Guid.NewGuid(),
            PresetName = "测试任务",
            Kind = ScheduleKind.Once,
            IsEnabled = true,
            TargetAtUtc = timeProvider.GetUtcNow()
        };
        await repo.SaveAsync(schedule);

        engine.Start();
        // 等待轮询执行
        await Task.Delay(500);
        engine.Stop();

        Assert.AreEqual(1, runner.ExecuteCallCount);
        Assert.AreEqual(schedule.PresetId, runner.LastPresetId);
    }

    [TestMethod]
    public async Task Engine_OnceSchedule_ExecutedThenDisabled()
    {
        var repo = new JsonScheduleRepository(Path.Combine(_directory, "schedules.json"));
        var runner = new FakeScheduleRunner();
        var timeProvider = new FakeTimeProvider(DateTimeOffset.UtcNow);
        var engine = new ScheduleEngine(repo, runner, timeProvider: timeProvider);

        var schedule = new ScheduleConfiguration
        {
            PresetId = Guid.NewGuid(),
            PresetName = "一次性任务",
            Kind = ScheduleKind.Once,
            IsEnabled = true,
            TargetAtUtc = timeProvider.GetUtcNow()
        };
        await repo.SaveAsync(schedule);

        engine.Start();
        await Task.Delay(500);
        engine.Stop();

        var saved = await repo.GetAsync(schedule.Id);
        Assert.IsNotNull(saved);
        Assert.IsFalse(saved.IsEnabled, "Once 类型执行后应自动禁用。");
        Assert.IsNotNull(saved.LastRunAtUtc);
    }

    [TestMethod]
    public async Task Engine_DisabledSchedule_NotTriggered()
    {
        var repo = new JsonScheduleRepository(Path.Combine(_directory, "schedules.json"));
        var runner = new FakeScheduleRunner();
        var timeProvider = new FakeTimeProvider(DateTimeOffset.UtcNow);
        var engine = new ScheduleEngine(repo, runner, timeProvider: timeProvider);

        var schedule = new ScheduleConfiguration
        {
            PresetId = Guid.NewGuid(),
            PresetName = "已禁用任务",
            Kind = ScheduleKind.Once,
            IsEnabled = false,
            TargetAtUtc = timeProvider.GetUtcNow()
        };
        await repo.SaveAsync(schedule);

        engine.Start();
        await Task.Delay(500);
        engine.Stop();

        Assert.AreEqual(0, runner.ExecuteCallCount);
    }

    [TestMethod]
    public async Task Engine_RunnerSkips_RecordsTriggerButNotSuccessfulRun()
    {
        var repo = new JsonScheduleRepository(Path.Combine(_directory, "schedules.json"));
        var runner = new FakeScheduleRunner { Result = ScheduleRunResult.Skipped };
        var timeProvider = new FakeTimeProvider(DateTimeOffset.UtcNow);
        var engine = new ScheduleEngine(repo, runner, timeProvider: timeProvider);
        var processedCount = 0;
        engine.ScheduleProcessed += (_, _) => processedCount++;

        var schedule = new ScheduleConfiguration
        {
            PresetId = Guid.NewGuid(),
            PresetName = "冲突任务",
            Kind = ScheduleKind.Once,
            IsEnabled = true,
            TargetAtUtc = timeProvider.GetUtcNow()
        };
        await repo.SaveAsync(schedule);

        engine.Start();
        await Task.Delay(500);
        engine.Stop();

        var saved = await repo.GetAsync(schedule.Id);
        Assert.IsNotNull(saved);
        Assert.IsFalse(saved.IsEnabled, "一次性调度被明确跳过后应关闭。 ");
        Assert.IsNotNull(saved.LastTriggeredAtUtc);
        Assert.IsNull(saved.LastRunAtUtc);
        Assert.AreEqual(ScheduleRunResult.Skipped, saved.LastResult);
        Assert.AreEqual(1, processedCount);
    }

    [TestMethod]
    public async Task Engine_WhenExecutionOutlastsPollingInterval_DoesNotOverlapPolls()
    {
        var repo = new JsonScheduleRepository(Path.Combine(_directory, "schedules.json"));
        var runner = new FakeScheduleRunner { Delay = TimeSpan.FromMilliseconds(150) };
        var timeProvider = new FakeTimeProvider(DateTimeOffset.UtcNow);
        var engine = new ScheduleEngine(
            repo,
            runner,
            timeProvider: timeProvider,
            pollingInterval: TimeSpan.FromMilliseconds(20));
        await repo.SaveAsync(new ScheduleConfiguration
        {
            PresetId = Guid.NewGuid(),
            PresetName = "长任务",
            Kind = ScheduleKind.Once,
            IsEnabled = true,
            TargetAtUtc = timeProvider.GetUtcNow()
        });

        engine.Start();
        await Task.Delay(250);
        engine.Stop();

        Assert.AreEqual(1, runner.ExecuteCallCount);
    }

    [TestMethod]
    public void Engine_StartStop_IsIdempotent()
    {
        var repo = new JsonScheduleRepository(Path.Combine(_directory, "schedules.json"));
        var runner = new FakeScheduleRunner();
        var engine = new ScheduleEngine(repo, runner);

        engine.Start();
        engine.Start(); // 不应抛异常
        Assert.IsTrue(engine.IsRunning);

        engine.Stop();
        engine.Stop(); // 不应抛异常
        Assert.IsFalse(engine.IsRunning);
    }

    private sealed class FakeScheduleRunner : IScheduleRunner
    {
        public ScheduleRunResult Result { get; set; } = ScheduleRunResult.Executed;
        public TimeSpan Delay { get; set; }
        public int ExecuteCallCount { get; private set; }
        public Guid? LastPresetId { get; private set; }

        public async Task<ScheduleRunResult> TryExecuteAsync(
            Guid presetId,
            string presetName,
            CancellationToken cancellationToken = default)
        {
            ExecuteCallCount++;
            LastPresetId = presetId;
            if (Delay > TimeSpan.Zero)
            {
                await Task.Delay(Delay, cancellationToken);
            }

            return Result;
        }
    }

    private sealed class FakeTimeProvider : TimeProvider
    {
        private DateTimeOffset _now;

        public FakeTimeProvider(DateTimeOffset now)
        {
            _now = now;
        }

        public override DateTimeOffset GetUtcNow() => _now;

        public void Advance(TimeSpan duration) => _now += duration;
    }
}
