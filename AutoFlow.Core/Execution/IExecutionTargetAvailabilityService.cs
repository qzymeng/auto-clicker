using AutoFlow.Core.Automation.Models;

namespace AutoFlow.Core.Execution;

public sealed record TargetAvailability(bool IsAvailable, string? Reason)
{
    public static TargetAvailability Available { get; } = new(true, null);

    public static TargetAvailability Unavailable(string reason) =>
        new(false, reason ?? throw new ArgumentNullException(nameof(reason)));
}

public interface IExecutionTargetAvailabilityService
{
    TargetAvailability Check(AutomationPreset preset, AutomationAction? action = null);
}

public sealed class AlwaysAvailableExecutionTargetService : IExecutionTargetAvailabilityService
{
    public TargetAvailability Check(AutomationPreset preset, AutomationAction? action = null)
    {
        ArgumentNullException.ThrowIfNull(preset);
        return TargetAvailability.Available;
    }
}

public class ExecutionTargetUnavailableException(string message) : InvalidOperationException(message);
