using System.Text.Json;

namespace AutoFlow.Storage.Recovery;

public sealed class ApplicationSessionMarker
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true
    };

    private readonly string _markerPath;
    private readonly TimeProvider _timeProvider;
    private SessionStartResult? _startResult;

    public ApplicationSessionMarker(string markerPath, TimeProvider? timeProvider = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(markerPath);
        _markerPath = Path.GetFullPath(markerPath);
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public SessionStartResult Start()
    {
        if (_startResult is not null)
        {
            return _startResult;
        }

        DateTimeOffset? previousStartedAt = null;
        var previousCrashed = File.Exists(_markerPath);
        if (previousCrashed)
        {
            try
            {
                var previous = JsonSerializer.Deserialize<SessionMarker>(
                    File.ReadAllText(_markerPath),
                    JsonOptions);
                previousStartedAt = previous?.StartedAtUtc;
            }
            catch (Exception exception) when (
                exception is JsonException or IOException)
            {
                // 文件仍然存在即可判定上次会话未正常结束，时间未知不影响恢复提示。
            }
        }

        var directory = Path.GetDirectoryName(_markerPath)!;
        Directory.CreateDirectory(directory);
        var current = new SessionMarker(Guid.NewGuid(), _timeProvider.GetUtcNow());
        var temporaryPath = $"{_markerPath}.{Guid.NewGuid():N}.tmp";
        File.WriteAllText(temporaryPath, JsonSerializer.Serialize(current, JsonOptions));
        File.Move(temporaryPath, _markerPath, overwrite: true);

        _startResult = new SessionStartResult(previousCrashed, previousStartedAt);
        return _startResult;
    }

    public void Complete()
    {
        if (File.Exists(_markerPath))
        {
            File.Delete(_markerPath);
        }
    }

    private sealed record SessionMarker(Guid SessionId, DateTimeOffset StartedAtUtc);
}

public sealed record SessionStartResult(
    bool PreviousSessionCrashed,
    DateTimeOffset? PreviousSessionStartedAtUtc);
