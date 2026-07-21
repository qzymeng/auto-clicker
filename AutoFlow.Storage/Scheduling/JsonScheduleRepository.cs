using System.Text.Json;
using System.Text.Json.Serialization;
using AutoFlow.Core.Scheduling;

namespace AutoFlow.Storage.Scheduling;

public sealed class JsonScheduleRepository : IScheduleRepository
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        AllowTrailingCommas = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly object _sync = new();
    private readonly string _filePath;
    private List<ScheduleConfiguration> _schedules;

    public JsonScheduleRepository(string filePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        _filePath = Path.GetFullPath(filePath);

        var directory = Path.GetDirectoryName(_filePath)
            ?? throw new ArgumentException("调度配置文件路径必须包含目录。", nameof(filePath));
        Directory.CreateDirectory(directory);

        _schedules = LoadFromFile();
    }

    public static JsonScheduleRepository CreateDefault()
    {
        var portableDirectory = Path.Combine(AppContext.BaseDirectory, "Config");

        try
        {
            EnsureDirectoryIsWritable(portableDirectory);
            return new JsonScheduleRepository(
                Path.Combine(portableDirectory, "schedules.json"));
        }
        catch (Exception exception) when (exception is UnauthorizedAccessException or IOException)
        {
            var localDirectory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "AutoFlow",
                "Config");
            return new JsonScheduleRepository(
                Path.Combine(localDirectory, "schedules.json"));
        }
    }

    public Task<IReadOnlyList<ScheduleConfiguration>> ListAsync(
        CancellationToken cancellationToken = default)
    {
        lock (_sync)
        {
            return Task.FromResult<IReadOnlyList<ScheduleConfiguration>>(
                _schedules.Select(schedule => schedule.Clone()).ToList().AsReadOnly());
        }
    }

    public Task<ScheduleConfiguration?> GetAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        lock (_sync)
        {
            return Task.FromResult(
                _schedules.FirstOrDefault(s => s.Id == id)?.Clone());
        }
    }

    public Task SaveAsync(
        ScheduleConfiguration schedule,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(schedule);

        lock (_sync)
        {
            var index = _schedules.FindIndex(s => s.Id == schedule.Id);
            if (index >= 0)
            {
                if (!_schedules[index].HasSameDefinition(schedule))
                {
                    schedule.LastTriggeredAtUtc = null;
                    schedule.LastRunAtUtc = null;
                    schedule.LastResult = null;
                }

                _schedules[index] = schedule.Clone();
            }
            else
            {
                _schedules.Add(schedule.Clone());
            }

            SaveToFile();
        }

        return Task.CompletedTask;
    }

    public Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        lock (_sync)
        {
            var removed = _schedules.RemoveAll(s => s.Id == id);
            if (removed > 0)
            {
                SaveToFile();
            }
        }

        return Task.CompletedTask;
    }

    private List<ScheduleConfiguration> LoadFromFile()
    {
        if (!File.Exists(_filePath))
        {
            return [];
        }

        try
        {
            var json = File.ReadAllText(_filePath);
            var wrapper = JsonSerializer.Deserialize<SchedulesWrapper>(json, JsonOptions);
            return wrapper?.Schedules?.ToList() ?? [];
        }
        catch (Exception exception) when (exception is JsonException or IOException)
        {
            var backupPath = $"{_filePath}.{Guid.NewGuid():N}.bak";
            try
            {
                File.Copy(_filePath, backupPath, overwrite: true);
            }
            catch (IOException)
            {
                // 忽略备份失败
            }

            return [];
        }
    }

    private void SaveToFile()
    {
        var temporaryPath = $"{_filePath}.{Guid.NewGuid():N}.tmp";
        var wrapper = new SchedulesWrapper { Schedules = _schedules };
        var json = JsonSerializer.Serialize(wrapper, JsonOptions);
        File.WriteAllText(temporaryPath, json);
        File.Move(temporaryPath, _filePath, overwrite: true);
    }

    private static void EnsureDirectoryIsWritable(string directory)
    {
        Directory.CreateDirectory(directory);
        var probe = Path.Combine(directory, $".autoflow-write-test-{Guid.NewGuid():N}.tmp");
        using (File.Create(probe))
        {
        }

        File.Delete(probe);
    }

    private sealed class SchedulesWrapper
    {
        public List<ScheduleConfiguration> Schedules { get; set; } = [];
    }
}
