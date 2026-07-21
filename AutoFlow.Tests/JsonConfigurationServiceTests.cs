using AutoFlow.Core.Configuration;
using AutoFlow.Storage.Configuration;
using AutoFlow.Core.HotKeys;

namespace AutoFlow.Tests;

[TestClass]
public sealed class JsonConfigurationServiceTests
{
    [TestMethod]
    public async Task LoadAsync_WhenFileIsMissing_CreatesDefaultConfiguration()
    {
        var testDirectory = CreateTestDirectory();

        try
        {
            var configurationPath = Path.Combine(testDirectory, "appsettings.json");
            var service = new JsonConfigurationService(configurationPath);

            var result = await service.LoadAsync();

            Assert.IsTrue(result.CreatedDefault);
            Assert.IsNull(result.InvalidBackupPath);
            Assert.AreEqual(3, result.Configuration.Recording.CountdownSeconds);
            Assert.AreEqual(CloseBehavior.Exit, result.Configuration.CloseBehavior);
            Assert.HasCount(7, result.Configuration.HotKeys.Bindings);
            Assert.IsTrue(File.Exists(configurationPath));
        }
        finally
        {
            Directory.Delete(testDirectory, recursive: true);
        }
    }

    [TestMethod]
    public async Task SaveAsync_ThenLoadAsync_PreservesConfiguration()
    {
        var testDirectory = CreateTestDirectory();

        try
        {
            var service = new JsonConfigurationService(Path.Combine(testDirectory, "appsettings.json"));
            var configuration = new AppConfiguration
            {
                Language = "en-US",
                CloseBehavior = CloseBehavior.MinimizeToTray,
                Recording = new RecordingConfiguration
                {
                    CountdownSeconds = 5,
                    DefaultMode = RecordingMode.FullTrajectory,
                    DefaultPrecision = RecordingPrecision.High
                },
                Logs = new LogConfiguration
                {
                    RetentionDays = 60,
                    MaximumFailureScreenshotsPerPreset = 250
                },
                HotKeys = new HotKeyConfiguration
                {
                    Bindings = HotKeyDefaults.Create()
                }
            };

            await service.SaveAsync(configuration);
            var result = await service.LoadAsync();

            Assert.IsFalse(result.CreatedDefault);
            Assert.AreEqual("en-US", result.Configuration.Language);
            Assert.AreEqual(5, result.Configuration.Recording.CountdownSeconds);
            Assert.AreEqual(RecordingMode.FullTrajectory, result.Configuration.Recording.DefaultMode);
            Assert.AreEqual(60, result.Configuration.Logs.RetentionDays);
            Assert.AreEqual(
                HotKeyCommand.StopRecording,
                result.Configuration.HotKeys.Bindings[5].Command);
        }
        finally
        {
            Directory.Delete(testDirectory, recursive: true);
        }
    }

    [TestMethod]
    public async Task LoadAsync_WhenJsonIsMalformed_BacksUpAndRestoresDefaults()
    {
        var testDirectory = CreateTestDirectory();

        try
        {
            var configurationPath = Path.Combine(testDirectory, "appsettings.json");
            await File.WriteAllTextAsync(configurationPath, "{ invalid json");
            var service = new JsonConfigurationService(configurationPath);

            var result = await service.LoadAsync();

            Assert.IsTrue(result.CreatedDefault);
            Assert.IsNotNull(result.InvalidBackupPath);
            Assert.IsTrue(File.Exists(result.InvalidBackupPath));
            Assert.AreEqual(3, result.Configuration.Recording.CountdownSeconds);
        }
        finally
        {
            Directory.Delete(testDirectory, recursive: true);
        }
    }

    [TestMethod]
    public async Task LoadAsync_WhenValueIsOutOfRange_BacksUpAndRestoresDefaults()
    {
        var testDirectory = CreateTestDirectory();

        try
        {
            var configurationPath = Path.Combine(testDirectory, "appsettings.json");
            await File.WriteAllTextAsync(
                configurationPath,
                """
                {
                  "language": "zh-CN",
                  "recording": {
                    "countdownSeconds": 99,
                    "defaultMode": "KeyPositions",
                    "defaultPrecision": "Standard"
                  }
                }
                """);
            var service = new JsonConfigurationService(configurationPath);

            var result = await service.LoadAsync();

            Assert.IsNotNull(result.InvalidBackupPath);
            Assert.AreEqual(3, result.Configuration.Recording.CountdownSeconds);
        }
        finally
        {
            Directory.Delete(testDirectory, recursive: true);
        }
    }

    private static string CreateTestDirectory()
    {
        var path = Path.Combine(Path.GetTempPath(), "AutoFlow.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }
}
