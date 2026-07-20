using System.Text.Json;
using AutoFlow.Core.Scheduling;

namespace AutoFlow.Tests;

[TestClass]
public sealed class ScheduleConfigurationTests
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true
    };

    [TestMethod]
    public void DefaultValues_AreCorrect()
    {
        var config = new ScheduleConfiguration();

        Assert.AreNotEqual(Guid.Empty, config.Id);
        Assert.AreEqual(Guid.Empty, config.PresetId);
        Assert.AreEqual(string.Empty, config.PresetName);
        Assert.AreEqual(ScheduleKind.Once, config.Kind);
        Assert.IsTrue(config.IsEnabled);
        Assert.IsNull(config.TargetAtUtc);
        Assert.AreEqual(default(TimeOnly), config.Time);
        Assert.IsEmpty(config.Days);
        Assert.AreEqual(0, config.IntervalMinutes);
        Assert.IsNull(config.LastRunAtUtc);
    }

    [TestMethod]
    public void JsonRoundtrip_PreservesAllFields()
    {
        var original = new ScheduleConfiguration
        {
            PresetId = Guid.NewGuid(),
            PresetName = "自动签到",
            Kind = ScheduleKind.Weekly,
            IsEnabled = true,
            Time = new TimeOnly(9, 30),
            Days = [DayOfWeek.Monday, DayOfWeek.Wednesday, DayOfWeek.Friday],
            IntervalMinutes = 0,
            TargetAtUtc = null,
            CreatedAtUtc = new DateTimeOffset(2026, 7, 20, 0, 0, 0, TimeSpan.Zero),
            UpdatedAtUtc = new DateTimeOffset(2026, 7, 20, 12, 0, 0, TimeSpan.Zero),
            LastRunAtUtc = new DateTimeOffset(2026, 7, 20, 9, 30, 0, TimeSpan.Zero)
        };

        var json = JsonSerializer.Serialize(original, JsonOptions);
        var deserialized = JsonSerializer.Deserialize<ScheduleConfiguration>(json, JsonOptions);

        Assert.IsNotNull(deserialized);
        Assert.AreEqual(original.Id, deserialized.Id);
        Assert.AreEqual(original.PresetId, deserialized.PresetId);
        Assert.AreEqual(original.PresetName, deserialized.PresetName);
        Assert.AreEqual(original.Kind, deserialized.Kind);
        Assert.AreEqual(original.IsEnabled, deserialized.IsEnabled);
        Assert.AreEqual(original.Time, deserialized.Time);
        CollectionAssert.AreEqual(original.Days, deserialized.Days);
        Assert.AreEqual(original.IntervalMinutes, deserialized.IntervalMinutes);
        Assert.AreEqual(original.TargetAtUtc, deserialized.TargetAtUtc);
        Assert.AreEqual(original.LastRunAtUtc, deserialized.LastRunAtUtc);
    }

    [TestMethod]
    public void JsonRoundtrip_OnceSchedule_WithTargetAt()
    {
        var targetAt = new DateTimeOffset(2026, 8, 1, 14, 0, 0, TimeSpan.FromHours(8));
        var original = new ScheduleConfiguration
        {
            PresetId = Guid.NewGuid(),
            PresetName = "一次性任务",
            Kind = ScheduleKind.Once,
            TargetAtUtc = targetAt
        };

        var json = JsonSerializer.Serialize(original, JsonOptions);
        var deserialized = JsonSerializer.Deserialize<ScheduleConfiguration>(json, JsonOptions);

        Assert.IsNotNull(deserialized);
        Assert.AreEqual(ScheduleKind.Once, deserialized.Kind);
        Assert.AreEqual(targetAt, deserialized.TargetAtUtc);
    }

    [TestMethod]
    public void JsonRoundtrip_IntervalSchedule()
    {
        var original = new ScheduleConfiguration
        {
            PresetId = Guid.NewGuid(),
            PresetName = "定时检查",
            Kind = ScheduleKind.Interval,
            IntervalMinutes = 30
        };

        var json = JsonSerializer.Serialize(original, JsonOptions);
        var deserialized = JsonSerializer.Deserialize<ScheduleConfiguration>(json, JsonOptions);

        Assert.IsNotNull(deserialized);
        Assert.AreEqual(ScheduleKind.Interval, deserialized.Kind);
        Assert.AreEqual(30, deserialized.IntervalMinutes);
    }
}
