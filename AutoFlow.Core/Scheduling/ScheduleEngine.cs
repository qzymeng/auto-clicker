using AutoFlow.Core.Logging;

namespace AutoFlow.Core.Scheduling;

public sealed class ScheduleEngine : IDisposable
{
    private static readonly TimeSpan PollingInterval = TimeSpan.FromSeconds(30);

    private readonly IScheduleRepository _repository;
    private readonly IScheduleRunner _runner;
    private readonly IAutoFlowLogger? _logger;
    private readonly TimeProvider _timeProvider;
    private readonly TimeSpan _pollingInterval;
    private readonly Lock _sync = new();
    private Timer? _timer;
    private int _pollInProgress;

    public ScheduleEngine(
        IScheduleRepository repository,
        IScheduleRunner runner,
        IAutoFlowLogger? logger = null,
        TimeProvider? timeProvider = null,
        TimeSpan? pollingInterval = null)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _runner = runner ?? throw new ArgumentNullException(nameof(runner));
        _logger = logger;
        _timeProvider = timeProvider ?? TimeProvider.System;
        _pollingInterval = pollingInterval ?? PollingInterval;
        if (_pollingInterval <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(pollingInterval));
        }
    }

    public bool IsRunning { get; private set; }

    public event EventHandler? ScheduleProcessed;

    public void Start()
    {
        lock (_sync)
        {
            if (IsRunning)
            {
                return;
            }

            IsRunning = true;
            _timer = new Timer(
                async _ => await PollAsync().ConfigureAwait(false),
                null,
                TimeSpan.Zero,
                _pollingInterval);
            _logger?.Log(LogLevel.Information, "schedule.engine-started", "调度引擎已启动。");
        }
    }

    public void Stop()
    {
        lock (_sync)
        {
            if (!IsRunning)
            {
                return;
            }

            IsRunning = false;
            _timer?.Dispose();
            _timer = null;
            _logger?.Log(LogLevel.Information, "schedule.engine-stopped", "调度引擎已停止。");
        }
    }

    public void Dispose()
    {
        Stop();
    }

    private async Task PollAsync()
    {
        if (Interlocked.Exchange(ref _pollInProgress, 1) != 0)
        {
            return;
        }

        try
        {
            var now = _timeProvider.GetUtcNow();
            var schedules = await _repository.ListAsync().ConfigureAwait(false);

            _logger?.Log(
                LogLevel.Debug,
                "schedule.poll",
                $"调度轮询：{schedules.Count} 条调度，当前 UTC：{now:O}");

            foreach (var schedule in schedules)
            {
                if (!ScheduleCalculator.IsDue(schedule, now))
                {
                    continue;
                }

                _logger?.Log(
                    LogLevel.Information,
                    "schedule.triggered",
                    $"定时任务触发：{schedule.PresetName}（{ScheduleCalculator.GetDescription(schedule)}）");

                schedule.LastTriggeredAtUtc = now;
                schedule.LastResult = null;
                await _repository.SaveAsync(schedule).ConfigureAwait(false);

                ScheduleRunResult result;
                try
                {
                    result = await _runner
                        .TryExecuteAsync(schedule.PresetId, schedule.PresetName)
                        .ConfigureAwait(false);
                }
                catch (Exception exception)
                {
                    result = ScheduleRunResult.Failed;
                    _logger?.Log(
                        LogLevel.Error,
                        "schedule.execution-failed",
                        $"定时任务执行异常：{schedule.PresetName}；{exception.Message}",
                        exception);
                }

                schedule.LastResult = result;
                if (result == ScheduleRunResult.Executed)
                {
                    schedule.LastRunAtUtc = now;
                }

                if (schedule.Kind == ScheduleKind.Once)
                {
                    schedule.IsEnabled = false;
                }

                await _repository.SaveAsync(schedule).ConfigureAwait(false);
                LogResult(schedule, result);
                NotifyScheduleProcessed();
            }
        }
        catch (Exception exception)
        {
            _logger?.Log(
                LogLevel.Error,
                "schedule.poll-failed",
                $"调度轮询异常：{exception.Message}",
                exception);
        }
        finally
        {
            Volatile.Write(ref _pollInProgress, 0);
        }
    }

    private void LogResult(ScheduleConfiguration schedule, ScheduleRunResult result)
    {
        var (level, eventId, message) = result switch
        {
            ScheduleRunResult.Executed => (
                LogLevel.Information,
                "schedule.executed",
                $"定时任务已执行：{schedule.PresetName}"),
            ScheduleRunResult.Skipped => (
                LogLevel.Information,
                "schedule.skipped",
                $"定时任务已跳过：{schedule.PresetName}"),
            _ => (
                LogLevel.Warning,
                "schedule.failed",
                $"定时任务执行失败：{schedule.PresetName}")
        };
        _logger?.Log(level, eventId, message);
    }

    private void NotifyScheduleProcessed()
    {
        try
        {
            ScheduleProcessed?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception exception)
        {
            _logger?.Log(
                LogLevel.Warning,
                "schedule.processed-notification-failed",
                $"刷新定时任务界面失败：{exception.Message}",
                exception);
        }
    }
}
