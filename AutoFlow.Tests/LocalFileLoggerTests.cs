using System.Text.Json;
using AutoFlow.Core.Logging;
using AutoFlow.Storage.Logging;

namespace AutoFlow.Tests;

[TestClass]
public sealed class LocalFileLoggerTests
{
    [TestMethod]
    public async Task LogAsync_WritesTextAndStructuredFiles()
    {
        var testDirectory = CreateTestDirectory();

        try
        {
            var logger = new LocalFileLogger(testDirectory);
            logger.Log(LogLevel.Information, "test.started", "测试已启动。");
            logger.Log(LogLevel.Error, "test.failed", "测试错误。", new InvalidOperationException("示例异常"));

            await logger.DisposeAsync();

            var text = await File.ReadAllTextAsync(logger.TextLogPath);
            var structuredLines = await File.ReadAllLinesAsync(logger.StructuredLogPath);

            StringAssert.Contains(text, "test.started");
            StringAssert.Contains(text, "示例异常");
            Assert.HasCount(2, structuredLines);

            using var firstEntry = JsonDocument.Parse(structuredLines[0]);
            Assert.AreEqual("Information", firstEntry.RootElement.GetProperty("level").GetString());
            Assert.AreEqual("test.started", firstEntry.RootElement.GetProperty("eventId").GetString());
        }
        finally
        {
            Directory.Delete(testDirectory, recursive: true);
        }
    }

    [TestMethod]
    public async Task Log_WhenCalledConcurrently_PersistsEveryEntry()
    {
        var testDirectory = CreateTestDirectory();

        try
        {
            var logger = new LocalFileLogger(testDirectory);

            Parallel.For(
                fromInclusive: 0,
                toExclusive: 100,
                index => logger.Log(LogLevel.Debug, "test.concurrent", $"日志项 {index}"));

            await logger.DisposeAsync();

            var structuredLines = await File.ReadAllLinesAsync(logger.StructuredLogPath);
            Assert.HasCount(100, structuredLines);
        }
        finally
        {
            Directory.Delete(testDirectory, recursive: true);
        }
    }

    private static string CreateTestDirectory()
    {
        var path = Path.Combine(Path.GetTempPath(), "AutoFlow.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }
}
