namespace AutoFlow.Core.Execution;

public interface IExecutionClock
{
    long GetTimestamp();

    TimeSpan GetElapsedTime(long startingTimestamp);

    Task DelayAsync(TimeSpan duration, CancellationToken cancellationToken);
}

public sealed class SystemExecutionClock(TimeProvider? timeProvider = null) : IExecutionClock
{
    private readonly TimeProvider _timeProvider = timeProvider ?? TimeProvider.System;

    public long GetTimestamp() => _timeProvider.GetTimestamp();

    public TimeSpan GetElapsedTime(long startingTimestamp)
    {
        return _timeProvider.GetElapsedTime(startingTimestamp);
    }

    public Task DelayAsync(TimeSpan duration, CancellationToken cancellationToken)
    {
        return Task.Delay(duration, _timeProvider, cancellationToken);
    }
}
