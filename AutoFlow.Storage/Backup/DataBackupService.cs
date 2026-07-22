using System.IO.Compression;
using System.Text.Json;
using AutoFlow.Core.Product;
using AutoFlow.Storage.Paths;

namespace AutoFlow.Storage.Backup;

public sealed class DataBackupService : IDataBackupService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true
    };

    private readonly ApplicationDataPaths _paths;
    private readonly string _applicationVersion;
    private readonly TimeProvider _timeProvider;

    public DataBackupService(
        ApplicationDataPaths paths,
        string applicationVersion,
        TimeProvider? timeProvider = null)
    {
        _paths = paths ?? throw new ArgumentNullException(nameof(paths));
        ArgumentException.ThrowIfNullOrWhiteSpace(applicationVersion);
        _applicationVersion = applicationVersion;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public async Task<DataBackupResult> CreateAsync(
        CancellationToken cancellationToken = default)
    {
        var backupDirectory = Path.Combine(_paths.BackupsDirectory, "Manual");
        Directory.CreateDirectory(backupDirectory);
        var archivePath = Path.Combine(
            backupDirectory,
            $"AutoFlow-data-backup-{_timeProvider.GetUtcNow():yyyyMMdd-HHmmss-fff}-{Guid.NewGuid():N}.zip");
        var files = EnumerateBackupFiles().ToArray();

        try
        {
            await using var stream = new FileStream(
                archivePath,
                FileMode.CreateNew,
                FileAccess.ReadWrite,
                FileShare.None,
                81920,
                FileOptions.Asynchronous);
            using var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true);
            foreach (var file in files)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var entry = archive.CreateEntry(file.EntryName, CompressionLevel.Optimal);
                await using var entryStream = entry.Open();
                await using var source = new FileStream(
                    file.SourcePath,
                    FileMode.Open,
                    FileAccess.Read,
                    FileShare.ReadWrite | FileShare.Delete,
                    81920,
                    FileOptions.Asynchronous | FileOptions.SequentialScan);
                await source.CopyToAsync(entryStream, cancellationToken).ConfigureAwait(false);
            }

            var manifestEntry = archive.CreateEntry("manifest.json", CompressionLevel.Optimal);
            await using (var manifestStream = manifestEntry.Open())
            {
                await JsonSerializer.SerializeAsync(
                    manifestStream,
                    new BackupManifest(
                        _applicationVersion,
                        _timeProvider.GetUtcNow(),
                        files.Select(file => file.EntryName).ToArray()),
                    JsonOptions,
                    cancellationToken).ConfigureAwait(false);
            }

            return new DataBackupResult(archivePath, files.Length);
        }
        catch
        {
            if (File.Exists(archivePath))
            {
                File.Delete(archivePath);
            }

            throw;
        }
    }

    private IEnumerable<BackupFile> EnumerateBackupFiles()
    {
        foreach (var pair in new[]
                 {
                     (Directory: _paths.ConfigDirectory, Root: "Config"),
                     (Directory: _paths.PresetsDirectory, Root: "Presets")
                 })
        {
            if (!Directory.Exists(pair.Directory))
            {
                continue;
            }

            foreach (var path in Directory.EnumerateFiles(
                         pair.Directory,
                         "*",
                         SearchOption.AllDirectories))
            {
                var fileName = Path.GetFileName(path);
                if (fileName.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase) ||
                    fileName.Contains("invalid-", StringComparison.OrdinalIgnoreCase) ||
                    fileName.EndsWith(".bak", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var relative = Path.GetRelativePath(pair.Directory, path).Replace('\\', '/');
                yield return new BackupFile(path, $"{pair.Root}/{relative}");
            }
        }
    }

    private sealed record BackupFile(string SourcePath, string EntryName);

    private sealed record BackupManifest(
        string ApplicationVersion,
        DateTimeOffset CreatedAtUtc,
        IReadOnlyList<string> Files);
}
