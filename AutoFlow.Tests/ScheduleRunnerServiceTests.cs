using AutoFlow.App.Execution;
using AutoFlow.App.Scheduling;
using AutoFlow.Core.Automation.Models;
using AutoFlow.Core.Automation.Presets;
using AutoFlow.Core.Displays;
using AutoFlow.Core.Execution;
using AutoFlow.Core.Scheduling;

namespace AutoFlow.Tests;

[TestClass]
public sealed class ScheduleRunnerServiceTests
{
    [TestMethod]
    public async Task TryExecuteAsync_FromScheduler_UsesUiThreadInvoker()
    {
        var preset = new AutomationPreset { Name = "测试预设" };
        var isInUiContext = false;
        var repository = new FakePresetRepository(preset, () => isInUiContext);
        var executionService = new FakeExecutionWorkflowService(() => isInUiContext);
        var runner = new ScheduleRunnerService(
            repository,
            executionService,
            (_, _, _) => Task.FromResult(false),
            async operation =>
            {
                isInUiContext = true;
                try
                {
                    return await operation();
                }
                finally
                {
                    isInUiContext = false;
                }
            });

        var result = await runner.TryExecuteAsync(preset.Id, preset.Name);

        Assert.AreEqual(ScheduleRunResult.Executed, result);
        Assert.IsTrue(executionService.WasStarted);
        Assert.IsFalse(
            repository.LoadWasInsideUiContext,
            "预设文件加载应在进入 UI 调度上下文前完成。");
    }

    private sealed class FakeExecutionWorkflowService(Func<bool> isInUiContext)
        : IExecutionWorkflowService
    {
        public event EventHandler<ExecutionSnapshot>? SnapshotChanged
        {
            add { }
            remove { }
        }

        public ExecutionSnapshot Snapshot => new(
            null,
            ExecutionState.Idle,
            0,
            0,
            0,
            null,
            TimeSpan.Zero);

        public bool IsActive
        {
            get
            {
                Assert.IsTrue(isInUiContext(), "执行服务必须在 UI 调度上下文中访问。");
                return false;
            }
        }

        public bool WasStarted { get; private set; }

        public IReadOnlyList<DisplayMonitorSnapshot> GetAvailableMonitors() => [];

        public Task<ExecutionResult> StartAsync(
            AutomationPreset preset,
            bool confirmInfiniteGroupRisk,
            bool isUnsavedVersion = false,
            CancellationToken cancellationToken = default)
        {
            Assert.IsTrue(isInUiContext(), "执行服务必须在 UI 调度上下文中启动。");
            WasStarted = true;
            return Task.FromResult(new ExecutionResult(
                Guid.NewGuid(),
                ExecutionState.Completed,
                false,
                1,
                0,
                TimeSpan.Zero));
        }

        public void Pause() { }

        public void Resume() { }

        public void Step() { }

        public Task StopAsync() => Task.CompletedTask;
    }

    private sealed class FakePresetRepository(
        AutomationPreset preset,
        Func<bool> isInUiContext) : IPresetRepository
    {
        public string PresetsDirectory => string.Empty;

        public bool LoadWasInsideUiContext { get; private set; }

        public Task<PresetCatalogResult> ListAsync(CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public async Task<AutomationPreset> LoadAsync(
            Guid presetId,
            CancellationToken cancellationToken = default)
        {
            LoadWasInsideUiContext = isInUiContext();
            await Task.Yield();
            return preset;
        }

        public Task SaveAsync(
            AutomationPreset preset,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<bool> ExistsAsync(
            Guid presetId,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<AutomationPreset> ReadExternalAsync(
            string sourcePath,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<PresetImportResult> ImportAsync(
            AutomationPreset preset,
            PresetImportConflictResolution conflictResolution,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task ExportAsync(
            AutomationPreset preset,
            string destinationPath,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task DeleteAsync(
            Guid presetId,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }
}
