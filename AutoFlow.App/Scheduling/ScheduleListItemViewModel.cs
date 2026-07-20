using AutoFlow.Core.Scheduling;

namespace AutoFlow.App.Scheduling;

public sealed class ScheduleListItemViewModel
{
    public ScheduleListItemViewModel(ScheduleConfiguration schedule)
    {
        Schedule = schedule ?? throw new ArgumentNullException(nameof(schedule));
        KindDescription = ScheduleCalculator.GetDescription(schedule);
        NextRunText = ScheduleCalculator.CalculateNextRunUtc(schedule, DateTimeOffset.UtcNow)?
            .ToLocalTime()
            .ToString("yyyy-MM-dd HH:mm") ?? "-";
    }

    public ScheduleConfiguration Schedule { get; }

    public string PresetName => Schedule.PresetName;

    public string KindDescription { get; }

    public string NextRunText { get; }

    public bool IsEnabled => Schedule.IsEnabled;
}
