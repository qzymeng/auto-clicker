using AutoFlow.Core.Configuration;

namespace AutoFlow.Core.Recording;

public sealed class RecordingActionCounter
{
    private readonly object _sync = new();
    private readonly RecordingOptions _options;
    private readonly Func<RawInputEvent, bool>? _shouldIgnore;
    private int _count;
    private long? _lastMoveTimestamp;
    private RawInputEvent? _pendingMouseDown;

    public RecordingActionCounter(
        RecordingOptions options,
        Func<RawInputEvent, bool>? shouldIgnore = null)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _shouldIgnore = shouldIgnore;
        _ = MouseSamplingPolicy.GetMinimumIntervalMs(options.Precision);
    }

    public int Count
    {
        get
        {
            lock (_sync)
            {
                return _count;
            }
        }
    }

    public void Add(RawInputEvent input)
    {
        ArgumentNullException.ThrowIfNull(input);

        if (input.IsInjected || input.IsAutoFlowInjected || input.IsStopShortcutEvent)
        {
            return;
        }

        var shouldIgnore = _shouldIgnore?.Invoke(input) == true;

        lock (_sync)
        {
            if (shouldIgnore)
            {
                if (input.Kind == RawInputEventKind.MouseButtonUp &&
                    _pendingMouseDown?.MouseButton == input.MouseButton)
                {
                    _pendingMouseDown = null;
                }

                return;
            }

            if (_options.Mode == RecordingMode.FullTrajectory)
            {
                AddFullTrajectory(input);
            }
            else
            {
                AddKeyPosition(input);
            }
        }
    }

    private void AddFullTrajectory(RawInputEvent input)
    {
        if (input.Kind == RawInputEventKind.MouseMove)
        {
            var minimumInterval = MouseSamplingPolicy.GetMinimumIntervalMs(_options.Precision);
            if (_lastMoveTimestamp is not null &&
                input.TimestampMilliseconds - _lastMoveTimestamp < minimumInterval)
            {
                return;
            }

            _lastMoveTimestamp = input.TimestampMilliseconds;
        }

        _count++;
    }

    private void AddKeyPosition(RawInputEvent input)
    {
        if (input.Kind == RawInputEventKind.MouseMove)
        {
            return;
        }

        if (input.Kind == RawInputEventKind.MouseButtonDown)
        {
            FlushPendingMouseDown();
            _pendingMouseDown = input;
            return;
        }

        if (input.Kind == RawInputEventKind.MouseButtonUp &&
            _pendingMouseDown?.MouseButton == input.MouseButton)
        {
            _pendingMouseDown = null;
            _count++;
            return;
        }

        FlushPendingMouseDown();
        _count++;
    }

    private void FlushPendingMouseDown()
    {
        if (_pendingMouseDown is null)
        {
            return;
        }

        _pendingMouseDown = null;
        _count++;
    }
}
