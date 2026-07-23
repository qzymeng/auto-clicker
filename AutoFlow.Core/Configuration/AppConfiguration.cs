namespace AutoFlow.Core.Configuration;

using AutoFlow.Core.HotKeys;

public sealed class AppConfiguration
{
    public int SchemaVersion { get; set; } = ConfigurationSchema.CurrentVersion;

    public string Language { get; set; } = "zh-CN";

    public CloseBehavior CloseBehavior { get; set; } = CloseBehavior.Exit;

    public bool RunAsAdministrator { get; set; }

    public RecordingConfiguration Recording { get; set; } = new();

    public LogConfiguration Logs { get; set; } = new();

    public HotKeyConfiguration HotKeys { get; set; } = new();
}

public sealed class HotKeyConfiguration
{
    public List<HotKeyBinding> Bindings { get; set; } = HotKeyDefaults.Create();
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
