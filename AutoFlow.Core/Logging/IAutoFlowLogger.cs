namespace AutoFlow.Core.Logging;

public interface IAutoFlowLogger : IAsyncDisposable
{
    void Log(LogLevel level, string eventId, string message, Exception? exception = null);
}
