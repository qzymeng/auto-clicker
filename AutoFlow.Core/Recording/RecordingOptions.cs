using AutoFlow.Core.Configuration;

namespace AutoFlow.Core.Recording;

public sealed record RecordingOptions(
    RecordingMode Mode,
    RecordingPrecision Precision);
