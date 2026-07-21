using AutoFlow.Core.Automation.Presets;
using AutoFlow.Core.Logging;
using AutoFlow.Core.Scheduling;
using AutoFlow.Core.Execution;
using AutoFlow.App.Execution;
using AutoFlow.Core.Execution.Preflight;
using AutoFlow.Core.Windows;
using AutoFlow.Core.Automation.Models;
using AutoFlow.Windows.Security;

namespace AutoFlow.App.Scheduling;

/// <summary>
/// IScheduleRunner 的 App 层实现。加载预设并协调执行，处理冲突。
/// </summary>
public sealed class ScheduleRunnerService : IScheduleRunner
{
    private readonly IPresetRepository _presetRepository;
    private readonly IExecutionWorkflowService _executionService;
    private readonly Func<Guid, string, string, Task<bool>> _conflictHandler;
    private readonly Func<Func<Task<ScheduleRunResult>>, Task<ScheduleRunResult>> _uiThreadInvoker;
    private readonly IAutoFlowLogger? _logger;
    private readonly IWindowCatalogService? _windowCatalogService;
    private readonly ProcessIntegrityService? _integrityService;
    private readonly Action<string>? _backgroundErrorHandler;

    public ScheduleRunnerService(
        IPresetRepository presetRepository,
        IExecutionWorkflowService executionService,
        Func<Guid, string, string, Task<bool>> conflictHandler,
        Func<Func<Task<ScheduleRunResult>>, Task<ScheduleRunResult>> uiThreadInvoker,
        IAutoFlowLogger? logger = null,
        IWindowCatalogService? windowCatalogService = null,
        ProcessIntegrityService? integrityService = null,
        Action<string>? backgroundErrorHandler = null)
    {
        _presetRepository = presetRepository
            ?? throw new ArgumentNullException(nameof(presetRepository));
        _executionService = executionService
            ?? throw new ArgumentNullException(nameof(executionService));
        _conflictHandler = conflictHandler
            ?? throw new ArgumentNullException(nameof(conflictHandler));
        _uiThreadInvoker = uiThreadInvoker
            ?? throw new ArgumentNullException(nameof(uiThreadInvoker));
        _logger = logger;
        _windowCatalogService = windowCatalogService;
        _integrityService = integrityService;
        _backgroundErrorHandler = backgroundErrorHandler;
    }

    public async Task<ScheduleRunResult> TryExecuteAsync(
        Guid presetId,
        string presetName,
        CancellationToken cancellationToken = default)
    {
        var preset = await _presetRepository.LoadAsync(presetId, cancellationToken)
            .ConfigureAwait(false);
        if (preset is null)
        {
            _logger?.Log(
                LogLevel.Warning,
                "schedule.preset-not-found",
                $"定时任务「{presetName}」关联的预设未找到。");
            return ScheduleRunResult.Failed;
        }

        return await _uiThreadInvoker(
                () => ExecuteOnUiThreadAsync(preset, presetName, cancellationToken))
            .ConfigureAwait(false);
    }

    private async Task<ScheduleRunResult> ExecuteOnUiThreadAsync(
        AutoFlow.Core.Automation.Models.AutomationPreset preset,
        string presetName,
        CancellationToken cancellationToken)
    {
        if (_executionService.IsActive)
        {
            _logger?.Log(
                LogLevel.Information,
                "schedule.conflict-detected",
                $"定时任务「{presetName}」触发时发现有任务正在执行。");
            var shouldStopAndRun = await _conflictHandler(
                preset.Id,
                presetName,
                "当前有任务正在执行。");
            if (!shouldStopAndRun)
            {
                return ScheduleRunResult.Skipped;
            }

            await _executionService.StopAsync();
        }

        try
        {
            var windowMatch = preset.TargetMode == TargetMode.GlobalScreen ||
                preset.WindowTarget is null || _windowCatalogService is null
                ? null
                : WindowTargetMatcher.Match(preset.WindowTarget, _windowCatalogService.GetVisibleWindows());
            var preflight = new ExecutionPreflightService().Check(
                preset,
                new ExecutionPreflightContext(
                    _executionService.GetAvailableMonitors(),
                    IsWindowTargetUnavailable: windowMatch?.Status == WindowTargetMatchStatus.NotFound,
                    IsWindowTargetAmbiguous: windowMatch?.Status == WindowTargetMatchStatus.Ambiguous,
                    HasHigherIntegrityTarget: windowMatch?.Window is { ProcessId: > 0 } window &&
                        _integrityService?.IsHigherIntegrityProcess(window.ProcessId) == true));
            if (preflight.IsBlocked)
            {
                var reason = string.Join(
                    "；",
                    preflight.Issues
                        .Where(issue => issue.Severity == PreflightSeverity.Blocking)
                        .Select(issue => issue.Message));
                _logger?.Log(
                    LogLevel.Warning,
                    "schedule.preflight-blocked",
                    $"定时任务「{presetName}」执行前检查未通过：{reason}");
                _backgroundErrorHandler?.Invoke($"定时任务「{presetName}」未执行：{reason}");
                return ScheduleRunResult.Failed;
            }

            var result = await _executionService.StartAsync(
                preset,
                confirmInfiniteGroupRisk: true,
                isUnsavedVersion: false,
                cancellationToken);
            _logger?.Log(
                LogLevel.Information,
                "schedule.execution-completed",
                $"定时任务「{presetName}」执行完成：{result.FinalState}，已执行 {result.ExecutedActionCount} 个动作。");
            return result.FinalState == ExecutionState.Completed
                ? ScheduleRunResult.Executed
                : ScheduleRunResult.Failed;
        }
        catch (Exception exception)
        {
            _logger?.Log(
                LogLevel.Error,
                "schedule.execution-failed",
                $"定时任务「{presetName}」执行异常：{exception.Message}",
                exception);
            _backgroundErrorHandler?.Invoke($"定时任务「{presetName}」执行失败，请查看日志。");
            return ScheduleRunResult.Failed;
        }
    }
}
