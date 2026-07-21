using AutoFlow.App.Settings;
using AutoFlow.Core.Configuration;
using AutoFlow.Core.Scheduling;
using AutoFlow.Infrastructure.Localization;

namespace AutoFlow.Tests;

[TestClass]
public sealed class SettingsPageViewModelTests
{
    [TestMethod]
    public async Task SaveAsync_WithValidValues_SavesConfigurationAndRegistersStartup()
    {
        var configuration = new AppConfiguration();
        var configurationService = new FakeConfigurationService();
        var startupService = new FakeBootStartupService();
        var viewModel = CreateViewModel(configuration, configurationService, startupService);
        viewModel.SelectedCloseBehavior = CloseBehavior.MinimizeToTray;
        viewModel.CountdownSeconds = 5;
        viewModel.SelectedRecordingMode = RecordingMode.FullTrajectory;
        viewModel.SelectedRecordingPrecision = RecordingPrecision.High;
        viewModel.RetentionDays = 60;
        viewModel.MaximumFailureScreenshotsPerPreset = 250;
        viewModel.IsStartupEnabled = true;

        var saved = await viewModel.SaveAsync();

        Assert.IsTrue(saved);
        Assert.AreEqual(1, configurationService.SaveCount);
        Assert.AreEqual(1, startupService.RegisterCount);
        Assert.AreEqual(CloseBehavior.MinimizeToTray, configuration.CloseBehavior);
        Assert.AreEqual(5, configuration.Recording.CountdownSeconds);
        Assert.AreEqual(RecordingMode.FullTrajectory, configuration.Recording.DefaultMode);
        Assert.AreEqual(60, configuration.Logs.RetentionDays);
        Assert.IsTrue(viewModel.IsStartupEnabled);
        Assert.IsFalse(viewModel.HasError);
    }

    [TestMethod]
    public async Task SaveAsync_WhenStartupRegistrationFails_RevertsStartupAndDoesNotSave()
    {
        var configuration = new AppConfiguration();
        var configurationService = new FakeConfigurationService();
        var startupService = new FakeBootStartupService
        {
            RegisterException = new InvalidOperationException("拒绝访问")
        };
        var viewModel = CreateViewModel(configuration, configurationService, startupService);
        viewModel.IsStartupEnabled = true;

        var saved = await viewModel.SaveAsync();

        Assert.IsFalse(saved);
        Assert.AreEqual(0, configurationService.SaveCount);
        Assert.IsFalse(viewModel.IsStartupEnabled);
        Assert.IsTrue(viewModel.HasError);
        StringAssert.Contains(viewModel.ErrorMessage, "拒绝访问");
    }

    [TestMethod]
    public async Task SaveAsync_WithInvalidRange_DoesNotChangeConfiguration()
    {
        var configuration = new AppConfiguration();
        var configurationService = new FakeConfigurationService();
        var startupService = new FakeBootStartupService();
        var viewModel = CreateViewModel(configuration, configurationService, startupService);
        viewModel.CountdownSeconds = 99;

        var saved = await viewModel.SaveAsync();

        Assert.IsFalse(saved);
        Assert.AreEqual(0, configurationService.SaveCount);
        Assert.AreEqual(3, configuration.Recording.CountdownSeconds);
        Assert.IsTrue(viewModel.HasError);
    }

    [TestMethod]
    public async Task SaveAsync_WhenConfigurationSaveFails_RollsBackStartupRegistration()
    {
        var configuration = new AppConfiguration();
        var configurationService = new FakeConfigurationService
        {
            SaveException = new IOException("配置不可写")
        };
        var startupService = new FakeBootStartupService();
        var viewModel = CreateViewModel(configuration, configurationService, startupService);
        viewModel.IsStartupEnabled = true;

        var saved = await viewModel.SaveAsync();

        Assert.IsFalse(saved);
        Assert.AreEqual(1, startupService.RegisterCount);
        Assert.AreEqual(1, startupService.UnregisterCount);
        Assert.IsFalse(startupService.Registered);
        Assert.IsFalse(viewModel.IsStartupEnabled);
        Assert.AreEqual(CloseBehavior.Exit, configuration.CloseBehavior);
    }

    private static SettingsPageViewModel CreateViewModel(
        AppConfiguration configuration,
        IConfigurationService configurationService,
        IBootStartupService startupService) =>
        new(
            configuration,
            configurationService,
            startupService,
            new ResourceLocalizationService("zh-CN"));

    private sealed class FakeConfigurationService : IConfigurationService
    {
        public string ConfigurationPath => "appsettings.json";

        public int SaveCount { get; private set; }

        public Exception? SaveException { get; init; }

        public Task<ConfigurationLoadResult> LoadAsync(
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task SaveAsync(
            AppConfiguration configuration,
            CancellationToken cancellationToken = default)
        {
            SaveCount++;
            if (SaveException is not null)
            {
                throw SaveException;
            }

            return Task.CompletedTask;
        }
    }

    private sealed class FakeBootStartupService : IBootStartupService
    {
        public bool Registered { get; private set; }

        public int RegisterCount { get; private set; }

        public int UnregisterCount { get; private set; }

        public Exception? RegisterException { get; init; }

        public bool IsRegistered() => Registered;

        public void Register()
        {
            RegisterCount++;
            if (RegisterException is not null)
            {
                throw RegisterException;
            }

            Registered = true;
        }

        public void Unregister()
        {
            UnregisterCount++;
            Registered = false;
        }
    }
}
