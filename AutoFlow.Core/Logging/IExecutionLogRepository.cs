namespace AutoFlow.Core.Logging;

public interface IExecutionLogRepository
{
    Task<IReadOnlyList<ExecutionLogSummary>> ListAsync(CancellationToken cancellationToken = default);

    Task DeleteAsync(Guid executionId, CancellationToken cancellationToken = default);
}
