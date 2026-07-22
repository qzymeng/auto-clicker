using System.Text.Json;
using AutoFlow.Core.Scheduling;
using AutoFlow.Storage.Configuration;
using AutoFlow.Storage.Scheduling;

namespace AutoFlow.Tests;

[TestClass]
public sealed class ScheduleMigrationTests
{
    [TestMethod]
    public async Task Constructor_WhenSchemaIsMissing_MigratesWithoutLosingSchedules()
    {
        var directory = CreateDirectory();
        try
        {
            var path = Path.Combine(directory, "schedules.json");
            var id = Guid.NewGuid();
            await File.WriteAllTextAsync(path, $$"""
                {
                  "schedules": [
                    {
                      "id": "{{id}}",
                      "name": "每日任务",
                      "presetId": "{{Guid.NewGuid()}}",
                      "kind": "Daily",
                      "isEnabled": true
                    }
                  ]
                }
                """);

            var repository = new JsonScheduleRepository(path);
            var schedules = await repository.ListAsync();

            Assert.HasCount(1, schedules);
            Assert.AreEqual(id, schedules[0].Id);
            using var document = JsonDocument.Parse(await File.ReadAllTextAsync(path));
            Assert.AreEqual(
                ScheduleSchema.CurrentVersion,
                document.RootElement.GetProperty("schemaVersion").GetInt32());
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    public async Task Constructor_WhenSchemaIsNewer_RejectsWithoutChangingFile()
    {
        var directory = CreateDirectory();
        try
        {
            var path = Path.Combine(directory, "schedules.json");
            var original = "{\"schemaVersion\":999,\"schedules\":[]}";
            await File.WriteAllTextAsync(path, original);

            Assert.ThrowsExactly<UnsupportedDataSchemaException>(
                () => new JsonScheduleRepository(path));

            Assert.AreEqual(original, await File.ReadAllTextAsync(path));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    private static string CreateDirectory()
    {
        var path = Path.Combine(Path.GetTempPath(), $"autoflow-schedule-migration-{Guid.NewGuid():N}");
        Directory.CreateDirectory(path);
        return path;
    }
}
