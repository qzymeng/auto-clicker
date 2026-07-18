namespace AutoFlow.Core.Configuration;

public sealed record ConfigurationLoadResult(
    AppConfiguration Configuration,
    bool CreatedDefault,
    string? InvalidBackupPath);
