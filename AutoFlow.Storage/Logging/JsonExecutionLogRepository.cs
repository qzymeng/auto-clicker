using System.Text.Json;
using System.Text.Json.Serialization;
using AutoFlow.Core.Logging;

namespace AutoFlow.Storage.Logging;

public sealed class JsonExecutionLogRepository : IExecutionLogRepository
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly string _executionsRoot;

    public JsonExecutionLogRepository(string executionsRoot)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(executionsRoot);
        _executionsRoot = executionsRoot;
    }

    public async Task<IReadOnlyList<ExecutionLogSummary>> ListAsync(
        CancellationToken cancellationToken = default)
    {
        if (!Directory.Exists(_executionsRoot))
        {
            return Array.Empty<ExecutionLogSummary>();
        }

        var summaries = new List<ExecutionLogSummary>();

        foreach (var presetDirectory in Directory.EnumerateDirectories(_executionsRoot))
        {
            foreach (var executionDirectory in Directory.EnumerateDirectories(presetDirectory))
            {
                cancellationToken.ThrowIfCancellationRequested();

                var summaryPath = Path.Combine(executionDirectory, "execution.json");
                if (!File.Exists(summaryPath))
                {
                    continue;
                }

                try
                {
                    var json = await File.ReadAllTextAsync(summaryPath, cancellationToken)
                        .ConfigureAwait(false);
                    var summary = JsonSerializer.Deserialize<ExecutionLogSummary>(json, JsonOptions);
                    if (summary is not null)
                    {
                        summaries.Add(summary);
                    }
                }
                catch (Exception exception) when (exception is JsonException or IOException)
                {
                    // Skip corrupted or unreadable summary files.
                }
            }
        }

        return summaries
            .OrderByDescending(s => s.StartedAt ?? DateTimeOffset.MinValue)
            .ToList();
    }

    public Task DeleteAsync(Guid executionId, CancellationToken cancellationToken = default)
    {
        if (!Directory.Exists(_executionsRoot))
        {
            return Task.CompletedTask;
        }

        foreach (var presetDirectory in Directory.EnumerateDirectories(_executionsRoot))
        {
            foreach (var executionDirectory in Directory.EnumerateDirectories(presetDirectory))
            {
                cancellationToken.ThrowIfCancellationRequested();

                var summaryPath = Path.Combine(executionDirectory, "execution.json");
                if (!File.Exists(summaryPath))
                {
                    continue;
                }

                try
                {
                    var json = File.ReadAllText(summaryPath);
                    var summary = JsonSerializer.Deserialize<ExecutionLogSummary>(json, JsonOptions);
                    if (summary is not null && summary.ExecutionId == executionId)
                    {
                        Directory.Delete(executionDirectory, recursive: true);

                        // Clean up empty preset directory.
                        if (!Directory.EnumerateFileSystemEntries(presetDirectory).Any())
                        {
                            Directory.Delete(presetDirectory);
                        }

                        return Task.CompletedTask;
                    }
                }
                catch (Exception exception) when (exception is JsonException or IOException)
                {
                    // Skip corrupted files.
                }
            }
        }

        return Task.CompletedTask;
    }
}
