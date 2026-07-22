using System.Text.Json;
using System.Text.Json.Nodes;
using AutoFlow.Core.Automation.Presets;
using AutoFlow.Core.Configuration;
using AutoFlow.Core.Scheduling;
using AutoFlow.Storage.Paths;

namespace AutoFlow.Storage.Backup;

public sealed class UpgradeBackupService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true
    };

    private readonly TimeProvider _timeProvider;

    public UpgradeBackupService(TimeProvider? timeProvider = null)
    {
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public string? CreateIfNeeded(
        ApplicationDataPaths paths,
        string sourceVersion,
        string targetVersion,
        bool force = false)
    {
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceVersion);
        ArgumentException.ThrowIfNullOrWhiteSpace(targetVersion);

        if (!force && !NeedsUpgrade(paths))
        {
            return null;
        }

        var upgradeRoot = Path.Combine(paths.BackupsDirectory, "Upgrade");
        Directory.CreateDirectory(upgradeRoot);
        var directory = Path.Combine(
            upgradeRoot,
            $"{_timeProvider.GetUtcNow():yyyyMMdd-HHmmss-fff}-from-{Sanitize(sourceVersion)}-to-{Sanitize(targetVersion)}-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);

        try
        {
            var files = new List<string>();
            CopyDirectory(paths.ConfigDirectory, Path.Combine(directory, "Config"), files, "Config");
            CopyDirectory(paths.PresetsDirectory, Path.Combine(directory, "Presets"), files, "Presets");
            var manifest = new UpgradeBackupManifest(
                sourceVersion,
                targetVersion,
                _timeProvider.GetUtcNow(),
                files);
            File.WriteAllText(
                Path.Combine(directory, "manifest.json"),
                JsonSerializer.Serialize(manifest, JsonOptions));
            Prune(upgradeRoot, keep: 3);
            return directory;
        }
        catch
        {
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, recursive: true);
            }

            throw;
        }
    }

    private static bool NeedsUpgrade(ApplicationDataPaths paths)
    {
        if (HasOlderSchema(
                Path.Combine(paths.ConfigDirectory, "appsettings.json"),
                ConfigurationSchema.CurrentVersion) ||
            HasOlderSchema(
                Path.Combine(paths.ConfigDirectory, "schedules.json"),
                ScheduleSchema.CurrentVersion))
        {
            return true;
        }

        if (!Directory.Exists(paths.PresetsDirectory))
        {
            return false;
        }

        return Directory.EnumerateFiles(paths.PresetsDirectory, "*.autoflow")
            .Any(path => HasOlderSchema(path, PresetSchema.CurrentVersion));
    }

    private static bool HasOlderSchema(string path, int currentVersion)
    {
        if (!File.Exists(path))
        {
            return false;
        }

        try
        {
            var root = JsonNode.Parse(File.ReadAllText(path))?.AsObject();
            var version = root?["schemaVersion"]?.GetValue<int>() ?? 1;
            return version < currentVersion;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static void CopyDirectory(
        string source,
        string destination,
        List<string> files,
        string manifestRoot)
    {
        if (!Directory.Exists(source))
        {
            return;
        }

        foreach (var sourcePath in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
        {
            if (sourcePath.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var relative = Path.GetRelativePath(source, sourcePath);
            var destinationPath = Path.Combine(destination, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(destinationPath)!);
            File.Copy(sourcePath, destinationPath, overwrite: false);
            files.Add(Path.Combine(manifestRoot, relative).Replace('\\', '/'));
        }
    }

    private static void Prune(string upgradeRoot, int keep)
    {
        foreach (var directory in new DirectoryInfo(upgradeRoot)
                     .EnumerateDirectories()
                     .OrderByDescending(item => item.Name, StringComparer.Ordinal)
                     .Skip(keep))
        {
            directory.Delete(recursive: true);
        }
    }

    private static string Sanitize(string value) => string.Concat(
        value.Select(character =>
            Path.GetInvalidFileNameChars().Contains(character) ? '-' : character));

    private sealed record UpgradeBackupManifest(
        string SourceVersion,
        string TargetVersion,
        DateTimeOffset CreatedAtUtc,
        IReadOnlyList<string> Files);
}
