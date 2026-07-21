using System.Threading.Channels;
using AutoFlow.Core.Recording;
using AutoFlow.Core.HotKeys;

namespace AutoFlow.Windows.Recording;

public sealed class GlobalInputRecorder : IAsyncDisposable
{
    private readonly object _sync = new();
    private readonly IRawInputSource _source;
    private Channel<RawInputEvent>? _channel;
    private Task? _consumerTask;
    private List<RawInputEvent>? _events;
    private Task<RecordingCaptureResult>? _stopTask;
    private RecordingCaptureResult? _lastResult;
    private long _droppedEventCount;
    private long _capturedEventCount;
    private bool _isRecording;

    public GlobalInputRecorder()
        : this(HotKeyDefaults.Create().Single(binding =>
            binding.Command == HotKeyCommand.StopRecording))
    {
    }

    public GlobalInputRecorder(HotKeyBinding? stopBinding)
        : this(new LowLevelInputHookService(stopBinding))
    {
    }

    internal GlobalInputRecorder(IRawInputSource source)
    {
        _source = source ?? throw new ArgumentNullException(nameof(source));
    }

    public event EventHandler? StopShortcutPressed;

    public event EventHandler<RawInputEvent>? InputCaptured;

    public bool IsRecording
    {
        get
        {
            lock (_sync)
            {
                return _isRecording;
            }
        }
    }

    public long CapturedEventCount => Interlocked.Read(ref _capturedEventCount);

    public IntPtr IgnoredWindowHandle
    {
        get => _source.IgnoredWindowHandle;
        set
        {
            if (IsRecording)
            {
                throw new InvalidOperationException("录制期间不能更改忽略窗口。");
            }

            _source.IgnoredWindowHandle = value;
        }
    }

    public void Start()
    {
        lock (_sync)
        {
            if (_isRecording || _stopTask is not null)
            {
                throw new InvalidOperationException("已有录制会话正在运行或停止中。");
            }

            _channel = Channel.CreateUnbounded<RawInputEvent>(new UnboundedChannelOptions
            {
                SingleReader = true,
                SingleWriter = false,
                AllowSynchronousContinuations = false
            });
            _events = [];
            _droppedEventCount = 0;
            _capturedEventCount = 0;
            _lastResult = null;
            _source.InputReceived += OnInputReceived;
            _source.StopShortcutPressed += OnStopShortcutPressed;

            try
            {
                _source.Start();
                _isRecording = true;
                _consumerTask = ConsumeAsync(_channel.Reader, _events);
            }
            catch
            {
                _source.InputReceived -= OnInputReceived;
                _source.StopShortcutPressed -= OnStopShortcutPressed;
                _channel.Writer.TryComplete();
                _channel = null;
                _events = null;
                throw;
            }
        }
    }

    public Task<RecordingCaptureResult> StopAsync()
    {
        lock (_sync)
        {
            if (_lastResult is not null)
            {
                return Task.FromResult(_lastResult);
            }

            if (_stopTask is not null)
            {
                return _stopTask;
            }

            if (!_isRecording)
            {
                _lastResult = new RecordingCaptureResult([], 0);
                return Task.FromResult(_lastResult);
            }

            _isRecording = false;
            _source.InputReceived -= OnInputReceived;
            _source.StopShortcutPressed -= OnStopShortcutPressed;

            try
            {
                _source.Stop();
            }
            finally
            {
                _channel!.Writer.TryComplete();
            }

            _stopTask = CompleteStopAsync(
                _consumerTask!,
                _events!,
                Interlocked.Read(ref _droppedEventCount));
            return _stopTask;
        }
    }

    public async ValueTask DisposeAsync()
    {
        await StopAsync().ConfigureAwait(false);
        _source.Dispose();
    }

    private void OnInputReceived(object? sender, RawInputEvent input)
    {
        var channel = _channel;

        if (channel is null || !channel.Writer.TryWrite(input))
        {
            Interlocked.Increment(ref _droppedEventCount);
            return;
        }

        Interlocked.Increment(ref _capturedEventCount);
        InputCaptured?.Invoke(this, input);
    }

    private void OnStopShortcutPressed(object? sender, EventArgs e)
    {
        StopShortcutPressed?.Invoke(this, EventArgs.Empty);
    }

    private static async Task ConsumeAsync(
        ChannelReader<RawInputEvent> reader,
        List<RawInputEvent> events)
    {
        await foreach (var input in reader.ReadAllAsync().ConfigureAwait(false))
        {
            events.Add(input);
        }
    }

    private async Task<RecordingCaptureResult> CompleteStopAsync(
        Task consumerTask,
        List<RawInputEvent> events,
        long droppedEventCount)
    {
        await consumerTask.ConfigureAwait(false);
        var result = new RecordingCaptureResult(events.ToArray(), droppedEventCount);

        lock (_sync)
        {
            _lastResult = result;
            _stopTask = null;
            _channel = null;
            _consumerTask = null;
            _events = null;
        }

        return result;
    }
}
