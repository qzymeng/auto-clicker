using System.Diagnostics;
using AutoFlow.Core.Automation.Models;

namespace AutoFlow.Core.Execution;

public sealed class AutomationExecutionContext
{
    private readonly Func<TimeSpan, CancellationToken, Task> _delayAsync;

    internal AutomationExecutionContext(
        AutomationPreset preset,
        Func<TimeSpan, CancellationToken, Task> delayAsync,
        Guid? executionId = null)
    {
        Preset = preset ?? throw new ArgumentNullException(nameof(preset));
        _delayAsync = delayAsync ?? throw new ArgumentNullException(nameof(delayAsync));
        ExecutionId = executionId ?? Guid.NewGuid();
        Stopwatch = Stopwatch.StartNew();
    }

    public Guid ExecutionId { get; }

    public AutomationPreset Preset { get; }

    public int CurrentActionIndex { get; internal set; }

    public int CurrentLoopIndex { get; internal set; }

    public string? CurrentActionName { get; internal set; }

    public Stopwatch Stopwatch { get; }

    public ExecutionState State { get; internal set; } = ExecutionState.Idle;

    internal bool IsStepExecution { get; set; }

    public Task DelayAsync(TimeSpan duration, CancellationToken cancellationToken)
    {
        return _delayAsync(duration, cancellationToken);
    }
}
