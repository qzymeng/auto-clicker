namespace AutoFlow.Core.Scheduling;

public static class ScheduleCalculator
{
    /// <summary>
    /// 判断调度配置在指定时间是否到期。
    /// </summary>
    public static bool IsDue(ScheduleConfiguration schedule, DateTimeOffset now)
    {
        if (!schedule.IsEnabled)
        {
            return false;
        }

        return schedule.Kind switch
        {
            ScheduleKind.Once => IsDueOnce(schedule, now),
            ScheduleKind.Daily => IsDueDaily(schedule, now),
            ScheduleKind.Weekly => IsDueWeekly(schedule, now),
            ScheduleKind.Interval => IsDueInterval(schedule, now),
            _ => false
        };
    }

    /// <summary>
    /// 计算调度配置的下次执行时间（UTC）。若已过期或无法计算，返回 null。
    /// </summary>
    public static DateTimeOffset? CalculateNextRunUtc(ScheduleConfiguration schedule, DateTimeOffset now)
    {
        if (!schedule.IsEnabled)
        {
            return null;
        }

        return schedule.Kind switch
        {
            ScheduleKind.Once => CalculateNextOnce(schedule, now),
            ScheduleKind.Daily => CalculateNextDaily(schedule, now),
            ScheduleKind.Weekly => CalculateNextWeekly(schedule, now),
            ScheduleKind.Interval => CalculateNextInterval(schedule, now),
            _ => null
        };
    }

    /// <summary>
    /// 生成调度类型的本地化描述文本。
    /// </summary>
    public static string GetDescription(ScheduleConfiguration schedule)
    {
        return schedule.Kind switch
        {
            ScheduleKind.Once => $"一次性：{FormatLocalTime(schedule.TargetAtUtc)}",
            ScheduleKind.Daily => $"每天 {schedule.Time:HH:mm}",
            ScheduleKind.Weekly => $"每{FormatDays(schedule.Days)} {schedule.Time:HH:mm}",
            ScheduleKind.Interval => $"每隔 {schedule.IntervalMinutes} 分钟",
            _ => "未知"
        };
    }

    private static bool IsDueOnce(ScheduleConfiguration schedule, DateTimeOffset now)
    {
        if (schedule.TargetAtUtc is not { } target || schedule.LastTriggeredAtUtc is not null)
        {
            return false;
        }

        // 到期后保留 90 秒补偿窗口，覆盖 30 秒轮询间隔，但绝不提前执行。
        return now >= target && now <= target.AddSeconds(90);
    }

    private static bool IsDueDaily(ScheduleConfiguration schedule, DateTimeOffset now)
    {
        var localNow = now.ToLocalTime();
        var targetTime = schedule.Time;

        // 到期后保留 90 秒补偿窗口，覆盖 30 秒轮询间隔，但绝不提前执行。
        var elapsed = (localNow.TimeOfDay - targetTime.ToTimeSpan()).TotalSeconds;
        if (elapsed < 0 || elapsed > 90)
        {
            return false;
        }

        // 检查今天是否已执行过（目标时间前后 2 分钟内）
        if (GetLastHandledAtUtc(schedule) is { } lastRun)
        {
            var localLastRun = lastRun.ToLocalTime();
            if (localLastRun.Date == localNow.Date)
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsDueWeekly(ScheduleConfiguration schedule, DateTimeOffset now)
    {
        var localNow = now.ToLocalTime();

        if (!schedule.Days.Contains(localNow.DayOfWeek))
        {
            return false;
        }

        var targetTime = schedule.Time;
        var elapsed = (localNow.TimeOfDay - targetTime.ToTimeSpan()).TotalSeconds;
        if (elapsed < 0 || elapsed > 90)
        {
            return false;
        }

        // 检查今天这个时间是否已执行过（目标时间前后 2 分钟内）
        if (GetLastHandledAtUtc(schedule) is { } lastRun)
        {
            var localLastRun = lastRun.ToLocalTime();
            if (localLastRun.Date == localNow.Date)
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsDueInterval(ScheduleConfiguration schedule, DateTimeOffset now)
    {
        if (schedule.IntervalMinutes <= 0)
        {
            return false;
        }

        var anchor = GetLastHandledAtUtc(schedule) ?? schedule.CreatedAtUtc;
        var elapsed = now - anchor;
        return elapsed.TotalMinutes >= schedule.IntervalMinutes;
    }

    private static DateTimeOffset? CalculateNextOnce(ScheduleConfiguration schedule, DateTimeOffset now)
    {
        return schedule.LastTriggeredAtUtc is null && schedule.TargetAtUtc > now
            ? schedule.TargetAtUtc
            : null;
    }

    private static DateTimeOffset? CalculateNextDaily(ScheduleConfiguration schedule, DateTimeOffset now)
    {
        var localNow = now.ToLocalTime();
        var targetTime = schedule.Time;
        var nextLocal = localNow.Date.Add(targetTime.ToTimeSpan());

        if (nextLocal <= localNow)
        {
            nextLocal = nextLocal.AddDays(1);
        }

        return nextLocal.ToUniversalTime();
    }

    private static DateTimeOffset? CalculateNextWeekly(ScheduleConfiguration schedule, DateTimeOffset now)
    {
        if (schedule.Days.Length == 0)
        {
            return null;
        }

        var localNow = now.ToLocalTime();
        var targetTime = schedule.Time;

        for (var offset = 0; offset <= 7; offset++)
        {
            var candidate = localNow.Date.AddDays(offset).Add(targetTime.ToTimeSpan());
            if (candidate <= localNow)
            {
                continue;
            }

            if (schedule.Days.Contains(candidate.DayOfWeek))
            {
                return candidate.ToUniversalTime();
            }
        }

        return null;
    }

    private static DateTimeOffset? CalculateNextInterval(ScheduleConfiguration schedule, DateTimeOffset now)
    {
        if (schedule.IntervalMinutes <= 0)
        {
            return null;
        }

        var anchor = GetLastHandledAtUtc(schedule) ?? schedule.CreatedAtUtc;
        var next = anchor.AddMinutes(schedule.IntervalMinutes);
        return next > now ? next : now;
    }

    private static DateTimeOffset? GetLastHandledAtUtc(ScheduleConfiguration schedule) =>
        schedule.LastTriggeredAtUtc ?? schedule.LastRunAtUtc;

    private static string FormatLocalTime(DateTimeOffset? utcTime)
    {
        if (utcTime is null)
        {
            return "未设置";
        }

        return utcTime.Value.ToLocalTime().ToString("yyyy-MM-dd HH:mm");
    }

    private static string FormatDays(DayOfWeek[] days)
    {
        if (days.Length == 0)
        {
            return "???";
        }

        var names = days.Select(d => d switch
        {
            DayOfWeek.Sunday => "日",
            DayOfWeek.Monday => "一",
            DayOfWeek.Tuesday => "二",
            DayOfWeek.Wednesday => "三",
            DayOfWeek.Thursday => "四",
            DayOfWeek.Friday => "五",
            DayOfWeek.Saturday => "六",
            _ => "?"
        });

        return "周" + string.Join("、", names);
    }
}
