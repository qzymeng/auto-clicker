using AutoFlow.Storage.Backup;
using AutoFlow.Storage.Paths;

namespace AutoFlow.Tests;

[TestClass]
public sealed class UpgradeBackupServiceTests
{
    [TestMethod]
    public void CreateIfNeeded_WhenLegacyDataExists_BacksUpBeforeMigrationAndKeepsThree()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"autoflow-upgrade-{Guid.NewGuid():N}");
        try
        {
            var paths = ApplicationDataPathResolver.Resolve(
                directory,
                Path.Combine(directory, "local"),
                _ => true);
            Directory.CreateDirectory(paths.ConfigDirectory);
            Directory.CreateDirectory(paths.PresetsDirectory);
            File.WriteAllText(Path.Combine(paths.ConfigDirectory, "appsettings.json"), "{}");
            File.WriteAllText(Path.Combine(paths.PresetsDirectory, "one.autoflow"), "{}");

            var service = new UpgradeBackupService();
            var first = service.CreateIfNeeded(paths, "0.11.0", "1.0.0");

            Assert.IsNotNull(first);
            Assert.IsTrue(File.Exists(Path.Combine(first, "Config", "appsettings.json")));
            Assert.IsTrue(File.Exists(Path.Combine(first, "Presets", "one.autoflow")));
            Assert.IsTrue(File.Exists(Path.Combine(first, "manifest.json")));

            for (var index = 0; index < 4; index++)
            {
                service.CreateIfNeeded(paths, $"0.11.{index + 1}", "1.0.0", force: true);
            }

            var upgradeRoot = Path.Combine(paths.BackupsDirectory, "Upgrade");
            Assert.HasCount(3, Directory.GetDirectories(upgradeRoot));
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
