using System.IO.Compression;
using AutoFlow.Storage.Backup;
using AutoFlow.Storage.Paths;

namespace AutoFlow.Tests;

[TestClass]
public sealed class DataBackupServiceTests
{
    [TestMethod]
    public async Task CreateAsync_IncludesConfigAndPresets_ButExcludesLogsAndTemporaryFiles()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"autoflow-manual-backup-{Guid.NewGuid():N}");
        try
        {
            var paths = ApplicationDataPathResolver.Resolve(
                directory,
                Path.Combine(directory, "local"),
                _ => true);
            Directory.CreateDirectory(paths.ConfigDirectory);
            Directory.CreateDirectory(paths.PresetsDirectory);
            Directory.CreateDirectory(paths.LogsDirectory);
            File.WriteAllText(Path.Combine(paths.ConfigDirectory, "appsettings.json"), "{}");
            File.WriteAllText(Path.Combine(paths.ConfigDirectory, "saving.tmp"), "secret");
            File.WriteAllText(Path.Combine(paths.ConfigDirectory, "appsettings.invalid-old.json"), "broken");
            File.WriteAllText(Path.Combine(paths.PresetsDirectory, "one.autoflow"), "{}");
            File.WriteAllText(Path.Combine(paths.LogsDirectory, "run.log"), "private log");

            var result = await new DataBackupService(paths, "1.0.0").CreateAsync();

            Assert.IsTrue(File.Exists(result.ArchivePath));
            using var archive = ZipFile.OpenRead(result.ArchivePath);
            var names = archive.Entries.Select(entry => entry.FullName).ToArray();
            CollectionAssert.Contains(names, "Config/appsettings.json");
            CollectionAssert.Contains(names, "Presets/one.autoflow");
            CollectionAssert.Contains(names, "manifest.json");
            Assert.IsFalse(names.Any(name => name.Contains("Logs", StringComparison.OrdinalIgnoreCase)));
            Assert.IsFalse(names.Any(name => name.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase)));
            Assert.IsFalse(names.Any(name => name.Contains("invalid-", StringComparison.OrdinalIgnoreCase)));
        }
        finally
        {
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, recursive: true);
            }
        }
    }
}
