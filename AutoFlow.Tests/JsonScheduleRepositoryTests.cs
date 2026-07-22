using AutoFlow.Core.Scheduling;
using AutoFlow.Storage.Scheduling;

namespace AutoFlow.Tests;

[TestClass]
public sealed class JsonScheduleRepositoryTests
{
    private string _directory = null!;

    [TestInitialize]
    public void Setup()
    {
        _directory = Path.Combine(Path.GetTempPath(), $"AutoFlow_ScheduleTest_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_directory);
    }

    [TestCleanup]
    public void Cleanup()
    {
        try { Directory.Delete(_directory, recursive: true); }
        catch { }
    }

    [TestMethod]
    public async Task ListAsync_EmptyRepository_ReturnsEmpty()
    {
        var repo = new JsonScheduleRepository(Path.Combine(_directory, "schedules.json"));

        var list = await repo.ListAsync();

        Assert.IsEmpty(list);
    }

    [TestMethod]
    public async Task SaveAsync_And_ListAsync_ReturnsSavedSchedule()
    {
        var repo = new JsonScheduleRepository(Path.Combine(_directory, "schedules.json"));
        var schedule = new ScheduleConfiguration
        {
            PresetId = Guid.NewGuid(),
            PresetName = "测试预设",
            Kind = ScheduleKind.Daily,
            Time = new TimeOnly(9, 0)
        };

        await repo.SaveAsync(schedule);
        var list = await repo.ListAsync();

        Assert.HasCount(1, list);
        Assert.AreEqual(schedule.Id, list[0].Id);
        Assert.AreEqual("测试预设", list[0].PresetName);
    }

    [TestMethod]
    public async Task SaveAsync_ExistingSchedule_Updates()
    {
        var repo = new JsonScheduleRepository(Path.Combine(_directory, "schedules.json"));
        var schedule = new ScheduleConfiguration
        {
            PresetId = Guid.NewGuid(),
            PresetName = "原始名称",
            Kind = ScheduleKind.Daily,
            Time = new TimeOnly(9, 0)
        };

        await repo.SaveAsync(schedule);
        schedule.PresetName = "修改后名称";
        await repo.SaveAsync(schedule);
        var list = await repo.ListAsync();

        Assert.HasCount(1, list);
        Assert.AreEqual("修改后名称", list[0].PresetName);
    }

    [TestMethod]
    public async Task SaveAsync_ChangedDefinition_ClearsExecutionHistory()
    {
        var repo = new JsonScheduleRepository(Path.Combine(_directory, "schedules.json"));
        var lastTriggered = DateTimeOffset.UtcNow.AddMinutes(-1);
        var schedule = new ScheduleConfiguration
        {
            PresetId = Guid.NewGuid(),
            PresetName = "测试预设",
            Kind = ScheduleKind.Daily,
            Time = new TimeOnly(9, 0),
            LastTriggeredAtUtc = lastTriggered,
            LastRunAtUtc = lastTriggered
        };
        await repo.SaveAsync(schedule);

        var edited = await repo.GetAsync(schedule.Id);
        Assert.IsNotNull(edited);
        edited.Time = new TimeOnly(9, 5);
        await repo.SaveAsync(edited);

        var saved = await repo.GetAsync(schedule.Id);
        Assert.IsNotNull(saved);
        Assert.IsNull(saved.LastTriggeredAtUtc);
        Assert.IsNull(saved.LastRunAtUtc);
    }

    [TestMethod]
    public async Task ListAsync_ReturnsIndependentSnapshots()
    {
        var repo = new JsonScheduleRepository(Path.Combine(_directory, "schedules.json"));
        var schedule = new ScheduleConfiguration
        {
            PresetId = Guid.NewGuid(),
            PresetName = "原始名称",
            Kind = ScheduleKind.Daily,
            Time = new TimeOnly(9, 0)
        };
        await repo.SaveAsync(schedule);

        var firstList = await repo.ListAsync();
        firstList[0].PresetName = "仅修改快照";
        var secondList = await repo.ListAsync();

        Assert.AreEqual("原始名称", secondList[0].PresetName);
    }

    [TestMethod]
    public async Task GetAsync_ExistingId_ReturnsSchedule()
    {
        var repo = new JsonScheduleRepository(Path.Combine(_directory, "schedules.json"));
        var schedule = new ScheduleConfiguration
        {
            PresetId = Guid.NewGuid(),
            PresetName = "查找测试",
            Kind = ScheduleKind.Weekly,
            Days = [DayOfWeek.Monday, DayOfWeek.Friday],
            Time = new TimeOnly(18, 0)
        };

        await repo.SaveAsync(schedule);
        var found = await repo.GetAsync(schedule.Id);

        Assert.IsNotNull(found);
        Assert.AreEqual("查找测试", found.PresetName);
        CollectionAssert.AreEqual(new[] { DayOfWeek.Monday, DayOfWeek.Friday }, found.Days);
    }

    [TestMethod]
    public async Task GetAsync_NonExistingId_ReturnsNull()
    {
        var repo = new JsonScheduleRepository(Path.Combine(_directory, "schedules.json"));

        var found = await repo.GetAsync(Guid.NewGuid());

        Assert.IsNull(found);
    }

    [TestMethod]
    public async Task DeleteAsync_ExistingSchedule_Removes()
    {
        var repo = new JsonScheduleRepository(Path.Combine(_directory, "schedules.json"));
        var schedule = new ScheduleConfiguration
        {
            PresetId = Guid.NewGuid(),
            PresetName = "删除测试",
            Kind = ScheduleKind.Once,
            TargetAtUtc = DateTimeOffset.UtcNow.AddDays(1)
        };

        await repo.SaveAsync(schedule);
        await repo.DeleteAsync(schedule.Id);
        var list = await repo.ListAsync();

        Assert.IsEmpty(list);
    }

    [TestMethod]
    public async Task Persistence_AfterNewInstance_LoadsExistingData()
    {
        var filePath = Path.Combine(_directory, "schedules.json");
        var schedule = new ScheduleConfiguration
        {
            PresetId = Guid.NewGuid(),
            PresetName = "持久化测试",
            Kind = ScheduleKind.Interval,
            IntervalMinutes = 30
        };

        var repo1 = new JsonScheduleRepository(filePath);
        await repo1.SaveAsync(schedule);

        var repo2 = new JsonScheduleRepository(filePath);
        var list = await repo2.ListAsync();

        Assert.HasCount(1, list);
        Assert.AreEqual("持久化测试", list[0].PresetName);
        Assert.AreEqual(30, list[0].IntervalMinutes);
    }

    [TestMethod]
    public async Task CorruptedFile_BackupsAndReturnsEmpty()
    {
        var filePath = Path.Combine(_directory, "schedules.json");
        File.WriteAllText(filePath, "{ invalid json !!!");

        var repo = new JsonScheduleRepository(filePath);
        var list = await repo.ListAsync();

        Assert.IsEmpty(list);
        Assert.IsNotNull(repo.RecoveryBackupPath);
        Assert.IsTrue(File.Exists(repo.RecoveryBackupPath));

        var backupFiles = Directory.GetFiles(_directory, "schedules.json.*.bak");
        Assert.IsNotEmpty(backupFiles, "损坏文件应被备份。");
    }
}
