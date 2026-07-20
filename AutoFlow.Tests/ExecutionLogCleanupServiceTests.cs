using AutoFlow.Core.Configuration;
using AutoFlow.Storage.Logging;

namespace AutoFlow.Tests;

[TestClass]
public sealed class ExecutionLogCleanupServiceTests
{
    [TestMethod]
    public void Clean_RemovesExpiredExecutionDirectoriesAndOldestExcessScreenshots()
    {
        var root = CreateTestDirectory();
        var now = new DateTimeOffset(2026, 7, 19, 12, 0, 0, TimeSpan.Zero);

        try
        {
            var preset = Directory.CreateDirectory(Path.Combine(root, "Preset_1"));
            var expired = CreateExecution(preset.FullName, "expired", now.AddDays(-31), 1);
            var current = CreateExecution(preset.FullName, "current", now.AddDays(-1), 3);
            var service = new ExecutionLogCleanupService();

            var result = service.Clean(root, new LogConfiguration
            {
                RetentionDays = 30,
                MaximumFailureScreenshotsPerPreset = 2
            }, now);

            Assert.AreEqual(1, result.DeletedExecutionDirectories);
            Assert.AreEqual(1, result.DeletedScreenshots);
            Assert.IsFalse(Directory.Exists(expired));
            Assert.IsTrue(Directory.Exists(current));
            Assert.HasCount(2, Directory.GetFiles(current, "*.png", SearchOption.AllDirectories));
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    [TestMethod]
    public void Clean_WhenRootDoesNotExist_ReturnsEmptyResult()
    {
        var root = Path.Combine(Path.GetTempPath(), $"autoflow-clean-missing-{Guid.NewGuid():N}");

        var result = new ExecutionLogCleanupService().Clean(
            root,
            new LogConfiguration(),
            DateTimeOffset.UtcNow);

        Assert.AreEqual(new ExecutionLogCleanupResult(0, 0), result);
    }

    private static string CreateExecution(
        string presetDirectory,
        string name,
        DateTimeOffset writeTime,
        int screenshotCount)
    {
        var execution = Directory.CreateDirectory(Path.Combine(presetDirectory, name));
        var screenshots = Directory.CreateDirectory(Path.Combine(execution.FullName, "Screenshots"));
        var summary = Path.Combine(execution.FullName, "execution.json");
        File.WriteAllText(summary, "{}");
        File.SetLastWriteTimeUtc(summary, writeTime.UtcDateTime);
        for (var index = 0; index < screenshotCount; index++)
        {
            var path = Path.Combine(screenshots.FullName, $"action_{index:000}_failed.png");
            File.WriteAllBytes(path, [1]);
            File.SetLastWriteTimeUtc(path, writeTime.AddMinutes(index).UtcDateTime);
        }

        Directory.SetLastWriteTimeUtc(screenshots.FullName, writeTime.UtcDateTime);
        Directory.SetLastWriteTimeUtc(execution.FullName, writeTime.UtcDateTime);
        return execution.FullName;
    }

    private static string CreateTestDirectory()
    {
        var path = Path.Combine(Path.GetTempPath(), $"autoflow-clean-{Guid.NewGuid():N}");
        Directory.CreateDirectory(path);
        return path;
    }
}
