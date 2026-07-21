using AutoFlow.App.Scheduling;
using AutoFlow.Core.Scheduling;
using AutoFlow.Infrastructure.Localization;

namespace AutoFlow.Tests;

[TestClass]
public sealed class ScheduleListItemViewModelTests
{
    [TestMethod]
    public void Constructor_WithSuccessfulRecord_FormatsExecutionAndSuccessTimes()
    {
        var triggeredAt = new DateTimeOffset(2026, 7, 21, 10, 43, 18, TimeSpan.Zero);
        var schedule = new ScheduleConfiguration
        {
            PresetName = "测试预设",
            Kind = ScheduleKind.Daily,
            Time = new TimeOnly(18, 43),
            LastTriggeredAtUtc = triggeredAt,
            LastRunAtUtc = triggeredAt,
            LastResult = ScheduleRunResult.Executed
        };

        var item = new ScheduleListItemViewModel(
            schedule,
            new ResourceLocalizationService("zh-CN"));
        var localTime = triggeredAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss");

        StringAssert.Contains(item.LastExecutionText, localTime);
        StringAssert.Contains(item.LastExecutionText, "成功");
        StringAssert.Contains(item.LastSuccessfulRunText, localTime);
    }

    [TestMethod]
    public void Constructor_WithoutRecord_ShowsEmptyState()
    {
        var item = new ScheduleListItemViewModel(
            new ScheduleConfiguration
            {
                PresetName = "测试预设",
                Kind = ScheduleKind.Daily,
                Time = new TimeOnly(9, 0)
            },
            new ResourceLocalizationService("zh-CN"));

        Assert.AreEqual("最近执行：尚无记录", item.LastExecutionText);
        Assert.AreEqual("最近成功：-", item.LastSuccessfulRunText);
    }
}
