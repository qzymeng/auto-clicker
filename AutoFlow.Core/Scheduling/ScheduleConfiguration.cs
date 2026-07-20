namespace AutoFlow.Core.Scheduling;

public sealed class ScheduleConfiguration
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid PresetId { get; set; }

    public string PresetName { get; set; } = string.Empty;

    public ScheduleKind Kind { get; set; }

    public bool IsEnabled { get; set; } = true;

    /// <summary>
    /// Once 类型的目标执行时间（UTC）。
    /// </summary>
    public DateTimeOffset? TargetAtUtc { get; set; }

    /// <summary>
    /// Daily/Weekly 类型的每天执行时间（本地时区）。
    /// </summary>
    public TimeOnly Time { get; set; }

    /// <summary>
    /// Weekly 类型的星期几集合。
    /// </summary>
    public DayOfWeek[] Days { get; set; } = [];

    /// <summary>
    /// Interval 类型的间隔分钟数。
    /// </summary>
    public int IntervalMinutes { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    /// <summary>
    /// 最近一次成功触发时间（UTC）。
    /// </summary>
    public DateTimeOffset? LastRunAtUtc { get; set; }
}
