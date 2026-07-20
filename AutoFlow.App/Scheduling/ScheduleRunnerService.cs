using AutoFlow.Core.Automation.Presets;
using AutoFlow.Core.Scheduling;
using AutoFlow.App.Execution;

namespace AutoFlow.App.Scheduling;

/// <summary>
/// IScheduleRunner 的 App 层实现。加载预设并协调执行，处理冲突。
/// </summary>
public sealed class ScheduleRunnerService : IScheduleRunner
{
    private readonly IPresetRepository _presetRepository;
    private readonly IExecutionWorkflowService _executionService;
    private readonly Func<Guid, string, string, Task<bool>> _conflictHandler;

    public ScheduleRunnerService(
        IPresetRepository presetRepository,
        IExecutionWorkflowService executionService,
        Func<Guid, string, string, Task<bool>> conflictHandler)
    {
        _presetRepository = presetRepository
            ?? throw new ArgumentNullException(nameof(presetRepository));
        _executionService = executionService
            ?? throw new ArgumentNullException(nameof(executionService));
        _conflictHandler = conflictHandler
            ?? throw new ArgumentNullException(nameof(conflictHandler));
    }

    public async Task<bool> TryExecuteAsync(
        Guid presetId,
        string presetName,
        CancellationToken cancellationToken = default)
    {
        if (_executionService.IsActive)
        {
            var shouldStopAndRun = await _conflictHandler(presetId, presetName, "当前有任务正在执行。")
                .ConfigureAwait(false);
            if (!shouldStopAndRun)
            {
                return false;
            }

            await _executionService.StopAsync().ConfigureAwait(false);
        }

        var preset = await _presetRepository.LoadAsync(presetId, cancellationToken)
            .ConfigureAwait(false);
        if (preset is null)
        {
            return false;
        }

        _ = _executionService.StartAsync(
            preset,
            confirmInfiniteGroupRisk: true,
            isUnsavedVersion: false,
            cancellationToken);
        return true;
    }
}
