namespace AutoFlow.Core.Execution;

public interface IExecutionObserver
{
    void Record(ExecutionEvent executionEvent);
}

public sealed class NullExecutionObserver : IExecutionObserver
{
    public void Record(ExecutionEvent executionEvent)
    {
        ArgumentNullException.ThrowIfNull(executionEvent);
    }
}
