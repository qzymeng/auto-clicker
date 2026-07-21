using AutoFlow.Core.Scheduling;

namespace AutoFlow.Tests;

[TestClass]
public sealed class ScheduleCalculatorTests
{
    [TestMethod]
    public void IsDue_DisabledSchedule_ReturnsFalse()
    {
        var schedule = new ScheduleConfiguration
        {
            Kind = ScheduleKind.Daily,
            IsEnabled = false,
            Time = new TimeOnly(9, 0)
        };
        var now = DateTimeOffset.UtcNow;

        Assert.IsFalse(ScheduleCalculator.IsDue(schedule, now));
    }

    [TestMethod]
    public void IsDue_Once_AfterTargetWithinWindow_ReturnsTrue()
    {
        var now = DateTimeOffset.UtcNow;
        var schedule = new ScheduleConfiguration
        {
            Kind = ScheduleKind.Once,
            IsEnabled = true,
            TargetAtUtc = now.AddSeconds(-10)
        };

        Assert.IsTrue(ScheduleCalculator.IsDue(schedule, now));
    }

    [TestMethod]
    public void IsDue_Once_BeforeTarget_ReturnsFalse()
    {
        var now = DateTimeOffset.UtcNow;
        var schedule = new ScheduleConfiguration
        {
            Kind = ScheduleKind.Once,
            IsEnabled = true,
            TargetAtUtc = now.AddSeconds(10)
        };

        Assert.IsFalse(ScheduleCalculator.IsDue(schedule, now));
    }

    [TestMethod]
    public void IsDue_Once_OutsideWindow_ReturnsFalse()
    {
        var now = DateTimeOffset.UtcNow;
        var schedule = new ScheduleConfiguration
        {
            Kind = ScheduleKind.Once,
            IsEnabled = true,
            TargetAtUtc = now.AddMinutes(5)
        };

        Assert.IsFalse(ScheduleCalculator.IsDue(schedule, now));
    }

    [TestMethod]
    public void IsDue_Once_Past_ReturnsFalse()
    {
        var now = DateTimeOffset.UtcNow;
        var schedule = new ScheduleConfiguration
        {
            Kind = ScheduleKind.Once,
            IsEnabled = true,
            TargetAtUtc = now.AddHours(-1)
        };

        Assert.IsFalse(ScheduleCalculator.IsDue(schedule, now));
    }

    [TestMethod]
    public void IsDue_Daily_AtTargetTime_ReturnsTrue()
    {
        var localNow = DateTimeOffset.Now;
        var schedule = new ScheduleConfiguration
        {
            Kind = ScheduleKind.Daily,
            IsEnabled = true,
            Time = TimeOnly.FromDateTime(localNow.DateTime)
        };

        Assert.IsTrue(ScheduleCalculator.IsDue(schedule, localNow));
    }

    [TestMethod]
    public void IsDue_Daily_BeforeTarget_ReturnsFalse()
    {
        var localNow = DateTimeOffset.Now;
        var schedule = new ScheduleConfiguration
        {
            Kind = ScheduleKind.Daily,
            IsEnabled = true,
            Time = TimeOnly.FromDateTime(localNow.AddMinutes(1).DateTime)
        };

        Assert.IsFalse(ScheduleCalculator.IsDue(schedule, localNow));
    }

    [TestMethod]
    public void IsDue_Daily_AlreadyRunToday_ReturnsFalse()
    {
        var localNow = DateTimeOffset.Now;
        var schedule = new ScheduleConfiguration
        {
            Kind = ScheduleKind.Daily,
            IsEnabled = true,
            Time = TimeOnly.FromDateTime(localNow.DateTime),
            LastRunAtUtc = localNow.AddMinutes(-1).ToUniversalTime()
        };

        Assert.IsFalse(ScheduleCalculator.IsDue(schedule, localNow));
    }

    [TestMethod]
    public void IsDue_Weekly_MatchingDay_ReturnsTrue()
    {
        var localNow = DateTimeOffset.Now;
        var schedule = new ScheduleConfiguration
        {
            Kind = ScheduleKind.Weekly,
            IsEnabled = true,
            Time = TimeOnly.FromDateTime(localNow.DateTime),
            Days = [localNow.DayOfWeek]
        };

        Assert.IsTrue(ScheduleCalculator.IsDue(schedule, localNow));
    }

    [TestMethod]
    public void IsDue_Weekly_BeforeTarget_ReturnsFalse()
    {
        var localNow = DateTimeOffset.Now;
        var schedule = new ScheduleConfiguration
        {
            Kind = ScheduleKind.Weekly,
            IsEnabled = true,
            Time = TimeOnly.FromDateTime(localNow.AddMinutes(1).DateTime),
            Days = [localNow.DayOfWeek]
        };

        Assert.IsFalse(ScheduleCalculator.IsDue(schedule, localNow));
    }

    [TestMethod]
    public void IsDue_Weekly_NonMatchingDay_ReturnsFalse()
    {
        var localNow = DateTimeOffset.Now;
        var nonMatchingDay = localNow.DayOfWeek == DayOfWeek.Sunday
            ? DayOfWeek.Monday
            : DayOfWeek.Sunday;
        var schedule = new ScheduleConfiguration
        {
            Kind = ScheduleKind.Weekly,
            IsEnabled = true,
            Time = TimeOnly.FromDateTime(localNow.DateTime),
            Days = [nonMatchingDay]
        };

        Assert.IsFalse(ScheduleCalculator.IsDue(schedule, localNow));
    }

    [TestMethod]
    public void IsDue_Interval_BeforeFirstFullInterval_ReturnsFalse()
    {
        var now = DateTimeOffset.UtcNow;
        var schedule = new ScheduleConfiguration
        {
            Kind = ScheduleKind.Interval,
            IsEnabled = true,
            IntervalMinutes = 30,
            CreatedAtUtc = now.AddMinutes(-10),
            LastRunAtUtc = null
        };

        Assert.IsFalse(ScheduleCalculator.IsDue(schedule, now));
    }

    [TestMethod]
    public void IsDue_Interval_AfterFirstFullInterval_ReturnsTrue()
    {
        var now = DateTimeOffset.UtcNow;
        var schedule = new ScheduleConfiguration
        {
            Kind = ScheduleKind.Interval,
            IsEnabled = true,
            IntervalMinutes = 30,
            CreatedAtUtc = now.AddMinutes(-31)
        };

        Assert.IsTrue(ScheduleCalculator.IsDue(schedule, now));
    }

    [TestMethod]
    public void IsDue_Interval_Elapsed_ReturnsTrue()
    {
        var now = DateTimeOffset.UtcNow;
        var schedule = new ScheduleConfiguration
        {
            Kind = ScheduleKind.Interval,
            IsEnabled = true,
            IntervalMinutes = 30,
            LastRunAtUtc = now.AddMinutes(-31)
        };

        Assert.IsTrue(ScheduleCalculator.IsDue(schedule, now));
    }

    [TestMethod]
    public void IsDue_Interval_NotYet_ReturnsFalse()
    {
        var now = DateTimeOffset.UtcNow;
        var schedule = new ScheduleConfiguration
        {
            Kind = ScheduleKind.Interval,
            IsEnabled = true,
            IntervalMinutes = 30,
            LastRunAtUtc = now.AddMinutes(-10)
        };

        Assert.IsFalse(ScheduleCalculator.IsDue(schedule, now));
    }

    [TestMethod]
    public void GetDescription_Daily_FormatsCorrectly()
    {
        var schedule = new ScheduleConfiguration
        {
            Kind = ScheduleKind.Daily,
            Time = new TimeOnly(9, 30)
        };

        Assert.AreEqual("每天 09:30", ScheduleCalculator.GetDescription(schedule));
    }

    [TestMethod]
    public void GetDescription_Weekly_FormatsCorrectly()
    {
        var schedule = new ScheduleConfiguration
        {
            Kind = ScheduleKind.Weekly,
            Time = new TimeOnly(18, 0),
            Days = [DayOfWeek.Monday, DayOfWeek.Wednesday, DayOfWeek.Friday]
        };

        Assert.AreEqual("每周一、三、五 18:00", ScheduleCalculator.GetDescription(schedule));
    }

    [TestMethod]
    public void GetDescription_Interval_FormatsCorrectly()
    {
        var schedule = new ScheduleConfiguration
        {
            Kind = ScheduleKind.Interval,
            IntervalMinutes = 45
        };

        Assert.AreEqual("每隔 45 分钟", ScheduleCalculator.GetDescription(schedule));
    }

    [TestMethod]
    public void CalculateNextRunUtc_Daily_ReturnsNextOccurrence()
    {
        var localNow = DateTimeOffset.Now;
        var pastTime = TimeOnly.FromDateTime(localNow.AddMinutes(-5).DateTime);
        var schedule = new ScheduleConfiguration
        {
            Kind = ScheduleKind.Daily,
            IsEnabled = true,
            Time = pastTime
        };

        var next = ScheduleCalculator.CalculateNextRunUtc(schedule, localNow);

        Assert.IsNotNull(next);
        Assert.IsTrue(next > localNow, "下次执行时间应在当前时间之后。");
    }

    [TestMethod]
    public void CalculateNextRunUtc_Disabled_ReturnsNull()
    {
        var schedule = new ScheduleConfiguration
        {
            Kind = ScheduleKind.Daily,
            IsEnabled = false,
            Time = new TimeOnly(9, 0)
        };

        Assert.IsNull(ScheduleCalculator.CalculateNextRunUtc(schedule, DateTimeOffset.UtcNow));
    }
}
