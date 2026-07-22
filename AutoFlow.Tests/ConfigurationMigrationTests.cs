using System.Text.Json;
using AutoFlow.Core.Configuration;
using AutoFlow.Storage.Configuration;

namespace AutoFlow.Tests;

[TestClass]
public sealed class ConfigurationMigrationTests
{
    [TestMethod]
    public async Task LoadAsync_WhenSchemaIsMissing_MigratesToCurrentSchema()
    {
        var directory = CreateDirectory();
        try
        {
            var path = Path.Combine(directory, "appsettings.json");
            await File.WriteAllTextAsync(path, """
                {
                  "language": "zh-CN",
                  "closeBehavior": "Exit",
                  "recording": {
                    "countdownSeconds": 3,
                    "defaultMode": "KeyPositions",
                    "defaultPrecision": "Standard"
                  },
                  "logs": {
                    "retentionDays": 30,
                    "maximumFailureScreenshotsPerPreset": 100
                  }
                }
                """);

            var result = await new JsonConfigurationService(path).LoadAsync();

            Assert.AreEqual(ConfigurationSchema.CurrentVersion, result.Configuration.SchemaVersion);
            using var document = JsonDocument.Parse(await File.ReadAllTextAsync(path));
            Assert.AreEqual(
                ConfigurationSchema.CurrentVersion,
                document.RootElement.GetProperty("schemaVersion").GetInt32());
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    public async Task LoadAsync_WhenSchemaIsNewer_RejectsWithoutChangingFile()
    {
        var directory = CreateDirectory();
        try
        {
            var path = Path.Combine(directory, "appsettings.json");
            var original = "{\"schemaVersion\":999,\"language\":\"zh-CN\"}";
            await File.WriteAllTextAsync(path, original);

            await Assert.ThrowsExactlyAsync<UnsupportedDataSchemaException>(
                () => new JsonConfigurationService(path).LoadAsync());

            Assert.AreEqual(original, await File.ReadAllTextAsync(path));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    private static string CreateDirectory()
    {
        var path = Path.Combine(Path.GetTempPath(), $"autoflow-config-migration-{Guid.NewGuid():N}");
        Directory.CreateDirectory(path);
        return path;
    }
}
