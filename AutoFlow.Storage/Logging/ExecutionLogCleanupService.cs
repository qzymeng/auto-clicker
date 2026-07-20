using AutoFlow.Core.Configuration;

namespace AutoFlow.Storage.Logging;

public sealed record ExecutionLogCleanupResult(
    int DeletedExecutionDirectories,
    int DeletedScreenshots);

public sealed class ExecutionLogCleanupService
{
    public ExecutionLogCleanupResult Clean(
        string executionsRoot,
        LogConfiguration configuration,
        DateTimeOffset now)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(executionsRoot);
        ArgumentNullException.ThrowIfNull(configuration);
        if (!Directory.Exists(executionsRoot))
        {
            return new ExecutionLogCleanupResult(0, 0);
        }

        var root = Path.GetFullPath(executionsRoot);
        var cutoff = now.UtcDateTime.AddDays(-configuration.RetentionDays);
        var deletedDirectories = 0;
        var deletedScreenshots = 0;

        foreach (var presetDirectory in Directory.EnumerateDirectories(root))
        {
            foreach (var executionDirectory in Directory.EnumerateDirectories(presetDirectory))
            {
                EnsureWithinRoot(root, executionDirectory);
                if (GetLatestWriteTimeUtc(executionDirectory) < cutoff)
                {
                    Directory.Delete(executionDirectory, recursive: true);
                    deletedDirectories++;
                }
            }

            if (!Directory.Exists(presetDirectory))
            {
                continue;
            }

            var screenshots = Directory
                .EnumerateFiles(presetDirectory, "*.png", SearchOption.AllDirectories)
                .Select(path => new FileInfo(path))
                .OrderByDescending(file => file.LastWriteTimeUtc)
                .ThenByDescending(file => file.FullName, StringComparer.OrdinalIgnoreCase)
                .Skip(configuration.MaximumFailureScreenshotsPerPreset)
                .ToArray();
            foreach (var screenshot in screenshots)
            {
                EnsureWithinRoot(root, screenshot.FullName);
                screenshot.Delete();
                deletedScreenshots++;
            }

            if (!Directory.EnumerateFileSystemEntries(presetDirectory).Any())
            {
                Directory.Delete(presetDirectory);
            }
        }

        return new ExecutionLogCleanupResult(deletedDirectories, deletedScreenshots);
    }

    private static DateTime GetLatestWriteTimeUtc(string directory)
    {
        var latest = Directory.GetLastWriteTimeUtc(directory);
        foreach (var path in Directory.EnumerateFileSystemEntries(
            directory,
            "*",
            SearchOption.AllDirectories))
        {
            var writeTime = File.Exists(path)
                ? File.GetLastWriteTimeUtc(path)
                : Directory.GetLastWriteTimeUtc(path);
            if (writeTime > latest)
            {
                latest = writeTime;
            }
        }

        return latest;
    }

    private static void EnsureWithinRoot(string root, string path)
    {
        var fullPath = Path.GetFullPath(path);
        var rootPrefix = root.EndsWith(Path.DirectorySeparatorChar)
            ? root
            : root + Path.DirectorySeparatorChar;
        if (!fullPath.StartsWith(rootPrefix, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("拒绝清理执行日志根目录之外的路径。");
        }
    }
}
