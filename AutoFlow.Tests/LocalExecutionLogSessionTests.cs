using System.Text.Json;
using AutoFlow.Core.Automation.Models;
using AutoFlow.Core.Execution;
using AutoFlow.Core.Logging;
using AutoFlow.Storage.Logging;

namespace AutoFlow.Tests;

[TestClass]
public sealed class LocalExecutionLogSessionTests
{
    [TestMethod]
    public async Task DisposeAsync_WritesDetailedLogsAndTaskSummaryWithoutInputPayload()
    {
        var root = CreateTestDirectory();
        var preset = AutomationPresetValidatorTests.CreatePreset(new TextInputAction
        {
            Name = "输入账号",
            Text = "绝不能写入日志的秘密"
        });
        var executionId = Guid.NewGuid();
        var startedAt = new DateTimeOffset(2026, 7, 19, 1, 2, 3, TimeSpan.Zero);

        try
        {
            var session = new LocalExecutionLogSession(root, preset, executionId);
            session.Record(CreateEvent(
                preset,
                executionId,
                ExecutionEventKind.TaskStarted,
                startedAt));
            session.Record(CreateEvent(
                preset,
                executionId,
                ExecutionEventKind.ActionStarted,
                startedAt.AddSeconds(1),
                preset.Actions[0],
                1));
            session.Record(CreateEvent(
                preset,
                executionId,
                ExecutionEventKind.ActionSucceeded,
                startedAt.AddSeconds(2),
                preset.Actions[0],
                1));
            session.Record(CreateEvent(
                preset,
                executionId,
                ExecutionEventKind.TaskCompleted,
                startedAt.AddSeconds(3)) with
            { LoopIndex = 1 });
            await session.DisposeAsync();

            var text = await File.ReadAllTextAsync(session.TaskLogPath);
            var jsonLines = await File.ReadAllTextAsync(session.StructuredLogPath);
            var summary = JsonSerializer.Deserialize<ExecutionLogSummary>(
                await File.ReadAllTextAsync(session.SummaryPath),
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            Assert.Contains("ActionStarted", text);
            Assert.Contains("ActionSucceeded", jsonLines);
            Assert.DoesNotContain("绝不能写入日志的秘密", text);
            Assert.DoesNotContain("绝不能写入日志的秘密", jsonLines);
            Assert.IsNotNull(summary);
            Assert.AreEqual("TaskCompleted", summary.FinalResult);
            Assert.AreEqual(1, summary.ExecutedActionCount);
            Assert.AreEqual(3000, summary.TotalDurationMs);
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    [TestMethod]
    public async Task CreateFailureScreenshotPath_UsesSafeUniqueNamesInsideSession()
    {
        var root = CreateTestDirectory();
        var preset = AutomationPresetValidatorTests.CreatePreset(
            new DelayAction { Name = "动作" });
        preset.Name = "非法/预设:*?";

        try
        {
            var session = new LocalExecutionLogSession(root, preset, Guid.NewGuid());
            var first = session.CreateFailureScreenshotPath(3);
            await File.WriteAllBytesAsync(first, [1]);
            var second = session.CreateFailureScreenshotPath(3);
            await session.DisposeAsync();

            Assert.IsTrue(first.StartsWith(session.DirectoryPath, StringComparison.OrdinalIgnoreCase));
            Assert.EndsWith("action_003_failed.png", first);
            Assert.EndsWith("action_003_failed_2.png", second);
            Assert.DoesNotContain(
                '/',
                Path.GetFileName(Path.GetDirectoryName(session.DirectoryPath)!));
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    private static ExecutionEvent CreateEvent(
        AutomationPreset preset,
        Guid executionId,
        ExecutionEventKind kind,
        DateTimeOffset timestamp,
        AutomationAction? action = null,
        int? actionIndex = null) => new(
            timestamp,
            kind,
            executionId,
            preset.Id,
            preset.Name,
            action?.Id,
            actionIndex,
            action?.Name,
            action?.Type);

    private static string CreateTestDirectory()
    {
        var path = Path.Combine(Path.GetTempPath(), $"autoflow-execution-log-{Guid.NewGuid():N}");
        Directory.CreateDirectory(path);
        return path;
    }
}
