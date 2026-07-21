using AutoFlow.Core.Displays;

namespace AutoFlow.Core.Execution.Preflight;

public sealed record ExecutionPreflightContext(
    IReadOnlyList<DisplayMonitorSnapshot> AvailableMonitors,
    bool IsUnsavedVersion = false,
    bool HasActiveExecution = false,
    bool IsWindowTargetUnavailable = false,
    bool IsWindowTargetAmbiguous = false,
    bool HasHigherIntegrityTarget = false);
