using System.Text.Json;
using System.Text.Json.Serialization;
using AutoFlow.Core.Logging;
using AutoFlow.Storage.Logging;

namespace AutoFlow.Tests;

[TestClass]
public sealed class JsonExecutionLogRepositoryTests
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() }
    };

    private string _testDirectory = null!;

    [TestInitialize]
    public void Setup()
    {
        _testDirectory = Path.Combine(Path.GetTempPath(), $"AutoFlow_Test_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_testDirectory);
    }

    [TestCleanup]
    public void Cleanup()
    {
        if (Directory.Exists(_testDirectory))
        {
            Directory.Delete(_testDirectory, recursive: true);
        }
    }

    [TestMethod]
    public async Task ListAsync_WhenNoExecutionsDirectory_ReturnsEmpty()
    {
        var repository = new JsonExecutionLogRepository(Path.Combine(_testDirectory, "NonExistent"));

        var result = await repository.ListAsync();

        Assert.AreEqual(0, result.Count);
    }

    [TestMethod]
    public async Task ListAsync_WhenEmptyDirectory_ReturnsEmpty()
    {
        var repository = new JsonExecutionLogRepository(_testDirectory);

        var result = await repository.ListAsync();

        Assert.AreEqual(0, result.Count);
    }

    [TestMethod]
    public async Task ListAsync_WhenValidSummariesExist_ReturnsSortedByDateDescending()
    {
        var presetDir = Path.Combine(_testDirectory, "TestPreset_abc123");
        Directory.CreateDirectory(presetDir);

        var olderExecutionDir = Path.Combine(presetDir, "20260101-120000-000_older");
        Directory.CreateDirectory(olderExecutionDir);
        var olderSummary = new ExecutionLogSummary(
            Guid.NewGuid(), Guid.NewGuid(), "TestPreset",
            new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 1, 1, 12, 1, 0, TimeSpan.Zero),
            "TaskCompleted", 1, 5, 0, 60000);
        await File.WriteAllTextAsync(
            Path.Combine(olderExecutionDir, "execution.json"),
            JsonSerializer.Serialize(olderSummary, JsonOptions));

        var newerExecutionDir = Path.Combine(presetDir, "20260701-120000-000_newer");
        Directory.CreateDirectory(newerExecutionDir);
        var newerSummary = new ExecutionLogSummary(
            Guid.NewGuid(), Guid.NewGuid(), "TestPreset",
            new DateTimeOffset(2026, 7, 1, 12, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 7, 1, 12, 1, 0, TimeSpan.Zero),
            "TaskCompleted", 1, 3, 0, 60000);
        await File.WriteAllTextAsync(
            Path.Combine(newerExecutionDir, "execution.json"),
            JsonSerializer.Serialize(newerSummary, JsonOptions));

        var repository = new JsonExecutionLogRepository(_testDirectory);

        var result = await repository.ListAsync();

        Assert.AreEqual(2, result.Count);
        Assert.AreEqual(newerSummary.ExecutionId, result[0].ExecutionId);
        Assert.AreEqual(olderSummary.ExecutionId, result[1].ExecutionId);
    }

    [TestMethod]
    public async Task ListAsync_SkipsCorruptedSummaryFiles()
    {
        var presetDir = Path.Combine(_testDirectory, "TestPreset_abc123");
        Directory.CreateDirectory(presetDir);

        var validDir = Path.Combine(presetDir, "20260701-120000-000_valid");
        Directory.CreateDirectory(validDir);
        var validSummary = new ExecutionLogSummary(
            Guid.NewGuid(), Guid.NewGuid(), "TestPreset",
            DateTimeOffset.UtcNow, DateTimeOffset.UtcNow,
            "TaskCompleted", 1, 3, 0, 60000);
        await File.WriteAllTextAsync(
            Path.Combine(validDir, "execution.json"),
            JsonSerializer.Serialize(validSummary, JsonOptions));

        var corruptedDir = Path.Combine(presetDir, "20260701-130000-000_corrupted");
        Directory.CreateDirectory(corruptedDir);
        await File.WriteAllTextAsync(
            Path.Combine(corruptedDir, "execution.json"),
            "not valid json");

        var repository = new JsonExecutionLogRepository(_testDirectory);

        var result = await repository.ListAsync();

        Assert.AreEqual(1, result.Count);
        Assert.AreEqual(validSummary.ExecutionId, result[0].ExecutionId);
    }

    [TestMethod]
    public async Task DeleteAsync_WhenExecutionExists_DeletesDirectory()
    {
        var presetDir = Path.Combine(_testDirectory, "TestPreset_abc123");
        Directory.CreateDirectory(presetDir);

        var executionDir = Path.Combine(presetDir, "20260701-120000-000_test");
        Directory.CreateDirectory(executionDir);
        var executionId = Guid.NewGuid();
        var summary = new ExecutionLogSummary(
            executionId, Guid.NewGuid(), "TestPreset",
            DateTimeOffset.UtcNow, DateTimeOffset.UtcNow,
            "TaskCompleted", 1, 3, 0, 60000);
        await File.WriteAllTextAsync(
            Path.Combine(executionDir, "execution.json"),
            JsonSerializer.Serialize(summary, JsonOptions));

        var repository = new JsonExecutionLogRepository(_testDirectory);

        await repository.DeleteAsync(executionId);

        Assert.IsFalse(Directory.Exists(executionDir));
    }

    [TestMethod]
    public async Task DeleteAsync_WhenExecutionExists_CleansUpEmptyPresetDirectory()
    {
        var presetDir = Path.Combine(_testDirectory, "TestPreset_abc123");
        Directory.CreateDirectory(presetDir);

        var executionDir = Path.Combine(presetDir, "20260701-120000-000_test");
        Directory.CreateDirectory(executionDir);
        var executionId = Guid.NewGuid();
        var summary = new ExecutionLogSummary(
            executionId, Guid.NewGuid(), "TestPreset",
            DateTimeOffset.UtcNow, DateTimeOffset.UtcNow,
            "TaskCompleted", 1, 3, 0, 60000);
        await File.WriteAllTextAsync(
            Path.Combine(executionDir, "execution.json"),
            JsonSerializer.Serialize(summary, JsonOptions));

        var repository = new JsonExecutionLogRepository(_testDirectory);

        await repository.DeleteAsync(executionId);

        Assert.IsFalse(Directory.Exists(presetDir));
    }

    [TestMethod]
    public async Task DeleteAsync_WhenExecutionNotFound_DoesNothing()
    {
        var repository = new JsonExecutionLogRepository(_testDirectory);

        await repository.DeleteAsync(Guid.NewGuid());

        // No exception means success.
    }

    [TestMethod]
    public async Task DeleteAsync_WhenNoExecutionsDirectory_DoesNothing()
    {
        var repository = new JsonExecutionLogRepository(Path.Combine(_testDirectory, "NonExistent"));

        await repository.DeleteAsync(Guid.NewGuid());

        // No exception means success.
    }
}
