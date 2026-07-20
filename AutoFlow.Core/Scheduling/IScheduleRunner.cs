namespace AutoFlow.Core.Scheduling;

/// <summary>
/// 由 App 层实现，负责加载预设并执行。调度引擎通过此契约触发定时任务。
/// </summary>
public interface IScheduleRunner
{
    /// <summary>
    /// 请求执行指定预设。若当前有任务运行，返回 false 表示冲突。
    /// </summary>
    Task<bool> TryExecuteAsync(Guid presetId, string presetName, CancellationToken cancellationToken = default);
}
