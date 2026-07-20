using AutoFlow.Core.Logging;

namespace AutoFlow.Core.Scheduling;

public sealed class ScheduleEngine : IDisposable
{
    private static readonly TimeSpan PollingInterval = TimeSpan.FromSeconds(30);

    private readonly IScheduleRepository _repository;
    private readonly IScheduleRunner _runner;
    private readonly IAutoFlowLogger? _logger;
    private readonly TimeProvider _timeProvider;
    private readonly Lock _sync = new();
    private Timer? _timer;

    public ScheduleEngine(
        IScheduleRepository repository,
        IScheduleRunner runner,
        IAutoFlowLogger? logger = null,
        TimeProvider? timeProvider = null)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _runner = runner ?? throw new ArgumentNullException(nameof(runner));
        _logger = logger;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public bool IsRunning { get; private set; }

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
                PollingInterval);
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

                var executed = await _runner
                    .TryExecuteAsync(schedule.PresetId, schedule.PresetName)
                    .ConfigureAwait(false);

                if (executed)
                {
                    schedule.LastRunAtUtc = now;

                    if (schedule.Kind == ScheduleKind.Once)
                    {
                        schedule.IsEnabled = false;
                    }

                    await _repository.SaveAsync(schedule).ConfigureAwait(false);
                    _logger?.Log(
                        LogLevel.Information,
                        "schedule.executed",
                        $"定时任务已执行：{schedule.PresetName}");
                }
                else
                {
                    _logger?.Log(
                        LogLevel.Warning,
                        "schedule.conflict",
                        $"定时任务冲突，等待用户处理：{schedule.PresetName}");
                }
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
    }
}
