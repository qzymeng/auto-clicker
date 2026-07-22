namespace AutoFlow.Storage.Paths;

public sealed class ApplicationDataPaths
{
    internal ApplicationDataPaths(
        string rootDirectory,
        ApplicationDataMode mode,
        bool hasReadOnlyPortableData,
        string? readOnlyPortableRoot)
    {
        RootDirectory = rootDirectory;
        Mode = mode;
        HasReadOnlyPortableData = hasReadOnlyPortableData;
        ReadOnlyPortableRoot = readOnlyPortableRoot;
    }

    public string RootDirectory { get; }

    public ApplicationDataMode Mode { get; }

    public bool HasReadOnlyPortableData { get; }

    public string? ReadOnlyPortableRoot { get; }

    public string ConfigDirectory => Path.Combine(RootDirectory, "Config");

    public string PresetsDirectory => Path.Combine(RootDirectory, "Presets");

    public string LogsDirectory => Path.Combine(RootDirectory, "Logs");

    public string ExecutionsDirectory => Path.Combine(LogsDirectory, "Executions");

    public string BackupsDirectory => Path.Combine(RootDirectory, "Backups");
}
