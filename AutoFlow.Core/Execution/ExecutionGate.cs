namespace AutoFlow.Core.Execution;

internal readonly record struct ExecutionGatePass(bool IsStep);

internal sealed class ExecutionGate
{
    private readonly object _sync = new();
    private TaskCompletionSource _changed = CreateSignal();
    private bool _isPaused;
    private int _stepPermits;

    public bool IsPaused
    {
        get
        {
            lock (_sync)
            {
                return _isPaused;
            }
        }
    }

    public void Reset(bool startPaused)
    {
        lock (_sync)
        {
            _isPaused = startPaused;
            _stepPermits = 0;
            Pulse();
        }
    }

    public void Pause()
    {
        lock (_sync)
        {
            _isPaused = true;
            _stepPermits = 0;
            Pulse();
        }
    }

    public void Resume()
    {
        lock (_sync)
        {
            _isPaused = false;
            _stepPermits = 0;
            Pulse();
        }
    }

    public void Step()
    {
        lock (_sync)
        {
            if (!_isPaused)
            {
                throw new InvalidOperationException("只有暂停状态才能单步执行。");
            }

            _stepPermits++;
            Pulse();
        }
    }

    public async Task<ExecutionGatePass> WaitAsync(CancellationToken cancellationToken)
    {
        while (true)
        {
            Task waitTask;

            lock (_sync)
            {
                if (!_isPaused)
                {
                    return new ExecutionGatePass(IsStep: false);
                }

                if (_stepPermits > 0)
                {
                    _stepPermits--;
                    return new ExecutionGatePass(IsStep: true);
                }

                waitTask = _changed.Task;
            }

            await waitTask.WaitAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    private static TaskCompletionSource CreateSignal()
    {
        return new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    private void Pulse()
    {
        var previous = _changed;
        _changed = CreateSignal();
        previous.TrySetResult();
    }
}
