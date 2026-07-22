using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Channels;
using AutoFlow.Core.Logging;
using AutoFlow.Storage.Paths;

namespace AutoFlow.Storage.Logging;

public sealed class LocalFileLogger : IAutoFlowLogger
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly Channel<LogEntry> _entries;
    private readonly StreamWriter _textWriter;
    private readonly StreamWriter _structuredWriter;
    private readonly Task _writerTask;
    private readonly TimeProvider _timeProvider;
    private int _isDisposed;

    public LocalFileLogger(string logDirectory, TimeProvider? timeProvider = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(logDirectory);

        _timeProvider = timeProvider ?? TimeProvider.System;
        Directory.CreateDirectory(logDirectory);

        var sessionName = $"autoflow-{_timeProvider.GetUtcNow():yyyyMMdd-HHmmss-fff}-{Environment.ProcessId}-{Guid.NewGuid():N}";
        TextLogPath = Path.Combine(logDirectory, $"{sessionName}.log");
        StructuredLogPath = Path.Combine(logDirectory, $"{sessionName}.jsonl");

        StreamWriter? textWriter = null;

        try
        {
            textWriter = CreateWriter(TextLogPath);
            _structuredWriter = CreateWriter(StructuredLogPath);
            _textWriter = textWriter;
        }
        catch
        {
            textWriter?.Dispose();
            throw;
        }

        _entries = Channel.CreateUnbounded<LogEntry>(new UnboundedChannelOptions
        {
            SingleReader = true,
            SingleWriter = false,
            AllowSynchronousContinuations = false
        });
        _writerTask = WriteEntriesAsync();
    }

    public string TextLogPath { get; }

    public string StructuredLogPath { get; }

    public static LocalFileLogger CreateDefault(TimeProvider? timeProvider = null)
    {
        var portableDirectory = Path.Combine(AppContext.BaseDirectory, "Logs");

        try
        {
            return new LocalFileLogger(portableDirectory, timeProvider);
        }
        catch (Exception exception) when (exception is UnauthorizedAccessException or IOException)
        {
            var localDirectory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "AutoFlow",
                "Logs");
            return new LocalFileLogger(localDirectory, timeProvider);
        }
    }

    public static LocalFileLogger Create(
        ApplicationDataPaths paths,
        TimeProvider? timeProvider = null)
    {
        ArgumentNullException.ThrowIfNull(paths);
        return new LocalFileLogger(paths.LogsDirectory, timeProvider);
    }

    public void Log(LogLevel level, string eventId, string message, Exception? exception = null)
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _isDisposed) != 0, this);
        ArgumentException.ThrowIfNullOrWhiteSpace(eventId);
        ArgumentNullException.ThrowIfNull(message);

        var entry = new LogEntry(
            _timeProvider.GetUtcNow(),
            level,
            eventId,
            message,
            exception?.ToString());

        if (!_entries.Writer.TryWrite(entry))
        {
            throw new InvalidOperationException("日志队列已关闭，无法写入新的日志项。");
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _isDisposed, 1) != 0)
        {
            return;
        }

        _entries.Writer.TryComplete();

        try
        {
            await _writerTask.ConfigureAwait(false);
        }
        finally
        {
            await _textWriter.DisposeAsync().ConfigureAwait(false);
            await _structuredWriter.DisposeAsync().ConfigureAwait(false);
        }
    }

    private static StreamWriter CreateWriter(string path)
    {
        var stream = new FileStream(
            path,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.Read,
            bufferSize: 4096,
            FileOptions.Asynchronous | FileOptions.SequentialScan);
        return new StreamWriter(stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
    }

    private async Task WriteEntriesAsync()
    {
        await foreach (var entry in _entries.Reader.ReadAllAsync().ConfigureAwait(false))
        {
            var textLine = $"[{entry.Timestamp:O}] [{entry.Level}] [{entry.EventId}] {entry.Message}";

            if (entry.Exception is not null)
            {
                textLine = $"{textLine}{Environment.NewLine}{entry.Exception}";
            }

            await _textWriter.WriteLineAsync(textLine).ConfigureAwait(false);
            await _structuredWriter.WriteLineAsync(JsonSerializer.Serialize(entry, JsonOptions)).ConfigureAwait(false);
        }

        await _textWriter.FlushAsync().ConfigureAwait(false);
        await _structuredWriter.FlushAsync().ConfigureAwait(false);
    }
}
