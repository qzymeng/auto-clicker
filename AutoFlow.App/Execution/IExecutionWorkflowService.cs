using AutoFlow.Core.Automation.Models;
using AutoFlow.Core.Execution;

namespace AutoFlow.App.Execution;

public interface IExecutionWorkflowService
{
    event EventHandler<ExecutionSnapshot>? SnapshotChanged;

    ExecutionSnapshot Snapshot { get; }

    bool IsActive { get; }

    Task<ExecutionResult> StartAsync(
        AutomationPreset preset,
        bool confirmInfiniteGroupRisk,
        bool isUnsavedVersion = false,
        CancellationToken cancellationToken = default);

    void Pause();

    void Resume();

    void Step();

    Task StopAsync();
}
