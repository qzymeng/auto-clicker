using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Channels;
using AutoFlow.Core.Automation.Models;
using AutoFlow.Core.Execution;
using AutoFlow.Core.Logging;

namespace AutoFlow.Storage.Logging;

public sealed class LocalExecutionLogSession : IExecutionObserver, IAsyncDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };
    private static readonly JsonSerializerOptions JsonLineOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly object _sync = new();
    private readonly Channel<ExecutionEvent> _events;
    private readonly StreamWriter _textWriter;
    private readonly StreamWriter _structuredWriter;
    private readonly Task _writerTask;
    private readonly AutomationPreset _preset;
    private readonly Guid _executionId;
    private DateTimeOffset? _startedAt;
    private DateTimeOffset? _endedAt;
    private ExecutionEventKind? _finalEventKind;
    private int _loopCount;
    private int _executedActionCount;
    private int _failedActionCount;
    private int _isDisposed;

    public LocalExecutionLogSession(
        string executionsRoot,
        AutomationPreset preset,
        Guid executionId,
        TimeProvider? timeProvider = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(executionsRoot);
        _preset = preset ?? throw new ArgumentNullException(nameof(preset));
        _executionId = executionId;
        var now = (timeProvider ?? TimeProvider.System).GetUtcNow();
        var presetDirectory = $"{SanitizePathSegment(preset.Name)}_{preset.Id:N}";
        DirectoryPath = Path.Combine(
            executionsRoot,
            presetDirectory,
            $"{now:yyyyMMdd-HHmmss-fff}_{executionId:N}");
        Directory.CreateDirectory(DirectoryPath);
        TaskLogPath = Path.Combine(DirectoryPath, "task.log");
        StructuredLogPath = Path.Combine(DirectoryPath, "execution.jsonl");
        SummaryPath = Path.Combine(DirectoryPath, "execution.json");
        ScreenshotDirectoryPath = Path.Combine(DirectoryPath, "Screenshots");
        _textWriter = CreateWriter(TaskLogPath);
        _structuredWriter = CreateWriter(StructuredLogPath);
        _events = Channel.CreateUnbounded<ExecutionEvent>(new UnboundedChannelOptions
        {
            SingleReader = true,
            SingleWriter = false,
            AllowSynchronousContinuations = false
        });
        _writerTask = WriteEventsAsync();
    }

    public string DirectoryPath { get; }

    public string TaskLogPath { get; }

    public string StructuredLogPath { get; }

    public string SummaryPath { get; }

    public string ScreenshotDirectoryPath { get; }

    public static string GetDefaultExecutionsRoot()
    {
        var portableRoot = Path.Combine(AppContext.BaseDirectory, "Logs", "Executions");
        try
        {
            EnsureDirectoryIsWritable(portableRoot);
            return portableRoot;
        }
        catch (Exception exception) when (exception is UnauthorizedAccessException or IOException)
        {
            var localRoot = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "AutoFlow",
                "Logs",
                "Executions");
            EnsureDirectoryIsWritable(localRoot);
            return localRoot;
        }
    }

    public void Record(ExecutionEvent executionEvent)
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _isDisposed) != 0, this);
        ArgumentNullException.ThrowIfNull(executionEvent);
        if (executionEvent.ExecutionId != _executionId)
        {
            throw new InvalidOperationException("执行事件不属于当前日志会话。");
        }

        UpdateSummary(executionEvent);
        if (!_events.Writer.TryWrite(executionEvent))
        {
            throw new InvalidOperationException("执行日志队列已关闭。");
        }
    }

    public string CreateFailureScreenshotPath(int actionIndex)
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _isDisposed) != 0, this);
        Directory.CreateDirectory(ScreenshotDirectoryPath);
        var baseName = $"action_{Math.Max(0, actionIndex):000}_failed";
        var path = Path.Combine(ScreenshotDirectoryPath, $"{baseName}.png");
        var suffix = 2;

        while (File.Exists(path))
        {
            path = Path.Combine(ScreenshotDirectoryPath, $"{baseName}_{suffix++}.png");
        }

        return path;
    }

    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _isDisposed, 1) != 0)
        {
            return;
        }

        _events.Writer.TryComplete();
        try
        {
            await _writerTask.ConfigureAwait(false);
        }
        finally
        {
            await _textWriter.DisposeAsync().ConfigureAwait(false);
            await _structuredWriter.DisposeAsync().ConfigureAwait(false);
        }

        await WriteSummaryAsync().ConfigureAwait(false);
    }

    private static StreamWriter CreateWriter(string path)
    {
        var stream = new FileStream(
            path,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.Read,
            4096,
            FileOptions.Asynchronous | FileOptions.SequentialScan);
        return new StreamWriter(stream, new UTF8Encoding(false));
    }

    private async Task WriteEventsAsync()
    {
        await foreach (var executionEvent in _events.Reader.ReadAllAsync().ConfigureAwait(false))
        {
            var action = executionEvent.ActionIndex is null
                ? string.Empty
                : $" 动作 {executionEvent.ActionIndex}: {executionEvent.ActionName}";
            var message = string.IsNullOrWhiteSpace(executionEvent.Message)
                ? string.Empty
                : $"；{executionEvent.Message}";
            await _textWriter.WriteLineAsync(
                $"[{executionEvent.Timestamp:O}] [{executionEvent.Kind}]{action}{message}")
                .ConfigureAwait(false);
            await _structuredWriter.WriteLineAsync(
                JsonSerializer.Serialize(executionEvent, JsonLineOptions)).ConfigureAwait(false);
        }

        await _textWriter.FlushAsync().ConfigureAwait(false);
        await _structuredWriter.FlushAsync().ConfigureAwait(false);
    }

    private void UpdateSummary(ExecutionEvent executionEvent)
    {
        lock (_sync)
        {
            _loopCount = Math.Max(_loopCount, executionEvent.LoopIndex);
            switch (executionEvent.Kind)
            {
                case ExecutionEventKind.TaskStarted:
                    _startedAt = executionEvent.Timestamp;
                    break;
                case ExecutionEventKind.TaskCompleted:
                case ExecutionEventKind.TaskStopped:
                case ExecutionEventKind.TaskFailed:
                    _endedAt = executionEvent.Timestamp;
                    _finalEventKind = executionEvent.Kind;
                    break;
                case ExecutionEventKind.ActionSucceeded:
                    _executedActionCount++;
                    break;
                case ExecutionEventKind.ActionSkipped:
                    _executedActionCount++;
                    _failedActionCount++;
                    break;
                case ExecutionEventKind.ActionFailed:
                    _failedActionCount++;
                    break;
            }
        }
    }

    private async Task WriteSummaryAsync()
    {
        ExecutionLogSummary summary;
        lock (_sync)
        {
            var duration = _startedAt is not null && _endedAt is not null
                ? Math.Max(0, (_endedAt.Value - _startedAt.Value).TotalMilliseconds)
                : 0;
            summary = new ExecutionLogSummary(
                _executionId,
                _preset.Id,
                _preset.Name,
                _startedAt,
                _endedAt,
                _finalEventKind?.ToString() ?? "Incomplete",
                _loopCount,
                _executedActionCount,
                _failedActionCount,
                (long)duration);
        }

        var temporaryPath = $"{SummaryPath}.{Guid.NewGuid():N}.tmp";
        await File.WriteAllTextAsync(
            temporaryPath,
            JsonSerializer.Serialize(summary, JsonOptions),
            new UTF8Encoding(false)).ConfigureAwait(false);
        File.Move(temporaryPath, SummaryPath);
    }

    private static string SanitizePathSegment(string value)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var characters = value
            .Trim()
            .Select(character => invalid.Contains(character) ? '_' : character)
            .Take(48)
            .ToArray();
        return characters.Length == 0 ? "Preset" : new string(characters);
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
}
