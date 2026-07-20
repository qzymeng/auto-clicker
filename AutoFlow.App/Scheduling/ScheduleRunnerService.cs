using AutoFlow.Core.Automation.Presets;
using AutoFlow.Core.Logging;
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
    private readonly IAutoFlowLogger? _logger;

    public ScheduleRunnerService(
        IPresetRepository presetRepository,
        IExecutionWorkflowService executionService,
        Func<Guid, string, string, Task<bool>> conflictHandler,
        IAutoFlowLogger? logger = null)
    {
        _presetRepository = presetRepository
            ?? throw new ArgumentNullException(nameof(presetRepository));
        _executionService = executionService
            ?? throw new ArgumentNullException(nameof(executionService));
        _conflictHandler = conflictHandler
            ?? throw new ArgumentNullException(nameof(conflictHandler));
        _logger = logger;
    }

    public async Task<bool> TryExecuteAsync(
        Guid presetId,
        string presetName,
        CancellationToken cancellationToken = default)
    {
        if (_executionService.IsActive)
        {
            _logger?.Log(
                LogLevel.Information,
                "schedule.conflict-detected",
                $"定时任务「{presetName}」触发时发现有任务正在执行。");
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
            _logger?.Log(
                LogLevel.Warning,
                "schedule.preset-not-found",
                $"定时任务「{presetName}」关联的预设未找到。");
            return false;
        }

        try
        {
            var result = await _executionService.StartAsync(
                preset,
                confirmInfiniteGroupRisk: true,
                isUnsavedVersion: false,
                cancellationToken);
            _logger?.Log(
                LogLevel.Information,
                "schedule.execution-completed",
                $"定时任务「{presetName}」执行完成：{result.FinalState}，已执行 {result.ExecutedActionCount} 个动作。");
            return true;
        }
        catch (Exception exception)
        {
            _logger?.Log(
                LogLevel.Error,
                "schedule.execution-failed",
                $"定时任务「{presetName}」执行异常：{exception.Message}",
                exception);
            return false;
        }
    }
}
