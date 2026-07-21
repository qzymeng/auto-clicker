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

    /// <summary>
    /// 最近一次被调度引擎处理的到期时间（UTC），用于防止同一到期点重复触发。
    /// </summary>
    public DateTimeOffset? LastTriggeredAtUtc { get; set; }

    /// <summary>
    /// 最近一次调度触发的处理结果。
    /// </summary>
    public ScheduleRunResult? LastResult { get; set; }

    public ScheduleConfiguration Clone() => new()
    {
        Id = Id,
        PresetId = PresetId,
        PresetName = PresetName,
        Kind = Kind,
        IsEnabled = IsEnabled,
        TargetAtUtc = TargetAtUtc,
        Time = Time,
        Days = [.. Days],
        IntervalMinutes = IntervalMinutes,
        CreatedAtUtc = CreatedAtUtc,
        UpdatedAtUtc = UpdatedAtUtc,
        LastRunAtUtc = LastRunAtUtc,
        LastTriggeredAtUtc = LastTriggeredAtUtc,
        LastResult = LastResult
    };

    public bool HasSameDefinition(ScheduleConfiguration other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return PresetId == other.PresetId &&
               Kind == other.Kind &&
               TargetAtUtc == other.TargetAtUtc &&
               Time == other.Time &&
               Days.Order().SequenceEqual(other.Days.Order()) &&
               IntervalMinutes == other.IntervalMinutes;
    }
}
