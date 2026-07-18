using AutoFlow.Core.Configuration;

namespace AutoFlow.Core.Recording;

public static class MouseSamplingPolicy
{
    public static int GetMinimumIntervalMs(RecordingPrecision precision)
    {
        return precision switch
        {
            RecordingPrecision.High => 8,
            RecordingPrecision.Standard => 20,
            RecordingPrecision.Low => 50,
            _ => throw new ArgumentOutOfRangeException(nameof(precision), precision, null)
        };
    }
}
