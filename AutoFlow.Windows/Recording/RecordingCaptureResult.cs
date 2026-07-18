using AutoFlow.Core.Recording;

namespace AutoFlow.Windows.Recording;

public sealed record RecordingCaptureResult(
    IReadOnlyList<RawInputEvent> Events,
    long DroppedEventCount);
