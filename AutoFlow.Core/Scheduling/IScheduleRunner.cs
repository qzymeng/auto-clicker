namespace AutoFlow.Core.Scheduling;

/// <summary>
/// 由 App 层实现，负责加载预设并执行。调度引擎通过此契约触发定时任务。
/// </summary>
public interface IScheduleRunner
{
    /// <summary>
    /// 请求执行指定预设，并返回本次触发的明确处理结果。
    /// </summary>
    Task<ScheduleRunResult> TryExecuteAsync(
        Guid presetId,
        string presetName,
        CancellationToken cancellationToken = default);
}
