namespace AutoFlow.Core.Product;

public interface IDataBackupService
{
    Task<DataBackupResult> CreateAsync(CancellationToken cancellationToken = default);
}

public sealed record DataBackupResult(string ArchivePath, int FileCount);
