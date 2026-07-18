namespace AutoFlow.Core.Configuration;

public sealed class AppConfiguration
{
    public string Language { get; set; } = "zh-CN";

    public CloseBehavior CloseBehavior { get; set; } = CloseBehavior.Exit;

    public RecordingConfiguration Recording { get; set; } = new();

    public LogConfiguration Logs { get; set; } = new();
}

public sealed class RecordingConfiguration
{
    public int CountdownSeconds { get; set; } = 3;

    public RecordingMode DefaultMode { get; set; } = RecordingMode.KeyPositions;

    public RecordingPrecision DefaultPrecision { get; set; } = RecordingPrecision.Standard;
}

public sealed class LogConfiguration
{
    public int RetentionDays { get; set; } = 30;

    public int MaximumFailureScreenshotsPerPreset { get; set; } = 100;
}
