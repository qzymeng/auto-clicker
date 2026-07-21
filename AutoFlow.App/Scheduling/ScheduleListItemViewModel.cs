using System.Globalization;
using AutoFlow.Core.Localization;
using AutoFlow.Core.Scheduling;

namespace AutoFlow.App.Scheduling;

public sealed class ScheduleListItemViewModel
{
    public ScheduleListItemViewModel(
        ScheduleConfiguration schedule,
        ILocalizationService localizationService)
    {
        Schedule = schedule ?? throw new ArgumentNullException(nameof(schedule));
        ArgumentNullException.ThrowIfNull(localizationService);
        KindDescription = ScheduleCalculator.GetDescription(schedule);
        NextRunText = ScheduleCalculator.CalculateNextRunUtc(schedule, DateTimeOffset.UtcNow)?
            .ToLocalTime()
            .ToString("yyyy-MM-dd HH:mm") ?? "-";
        LastExecutionText = BuildLastExecutionText(schedule, localizationService);
        LastSuccessfulRunText = schedule.LastRunAtUtc is { } lastRun
            ? string.Format(
                CultureInfo.CurrentCulture,
                localizationService.GetString("ScheduleLastSuccessFormat"),
                lastRun.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss"))
            : localizationService.GetString("ScheduleLastSuccessNone");
    }

    public ScheduleConfiguration Schedule { get; }

    public string PresetName => Schedule.PresetName;

    public string KindDescription { get; }

    public string NextRunText { get; }

    public string LastExecutionText { get; }

    public string LastSuccessfulRunText { get; }

    public bool IsEnabled => Schedule.IsEnabled;

    private static string BuildLastExecutionText(
        ScheduleConfiguration schedule,
        ILocalizationService localizationService)
    {
        var triggeredAt = schedule.LastTriggeredAtUtc ?? schedule.LastRunAtUtc;
        if (triggeredAt is null)
        {
            return localizationService.GetString("ScheduleLastExecutionNone");
        }

        var effectiveResult = schedule.LastResult ??
            (schedule.LastRunAtUtc is not null ? ScheduleRunResult.Executed : null);
        var resultKey = effectiveResult switch
        {
            ScheduleRunResult.Executed => "ScheduleResultExecuted",
            ScheduleRunResult.Skipped => "ScheduleResultSkipped",
            ScheduleRunResult.Failed => "ScheduleResultFailed",
            _ => "ScheduleResultPending"
        };
        return string.Format(
            CultureInfo.CurrentCulture,
            localizationService.GetString("ScheduleLastExecutionFormat"),
            triggeredAt.Value.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss"),
            localizationService.GetString(resultKey));
    }
}
