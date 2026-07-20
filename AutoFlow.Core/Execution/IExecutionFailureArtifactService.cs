using AutoFlow.Core.Automation.Models;

namespace AutoFlow.Core.Execution;

public sealed record ExecutionFailureContext(
    Guid ExecutionId,
    Guid PresetId,
    string PresetName,
    Guid ActionId,
    int ActionIndex,
    string ActionName,
    ActionType ActionType,
    int RetryCount,
    string? ErrorMessage);

public interface IExecutionFailureArtifactService
{
    ValueTask CaptureAsync(
        ExecutionFailureContext context,
        CancellationToken cancellationToken = default);
}

public sealed class NullExecutionFailureArtifactService : IExecutionFailureArtifactService
{
    public ValueTask CaptureAsync(
        ExecutionFailureContext context,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(context);
        cancellationToken.ThrowIfCancellationRequested();
        return ValueTask.CompletedTask;
    }
}
