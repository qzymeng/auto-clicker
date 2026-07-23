using AutoFlow.App.Settings;
using AutoFlow.Core.Configuration;
using AutoFlow.Core.Scheduling;
using AutoFlow.Infrastructure.Localization;
using AutoFlow.App.HotKeys;
using AutoFlow.Core.HotKeys;
using AutoFlow.Core.Input;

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

    [TestMethod]
    public async Task SaveAsync_WhenHotKeyRegistrationFails_DoesNotSaveConfiguration()
    {
        var configuration = new AppConfiguration();
        var configurationService = new FakeConfigurationService();
        var controller = new FakeHotKeyController
        {
            ApplyException = new InvalidOperationException("快捷键已被占用")
        };
        var viewModel = CreateViewModel(
            configuration,
            configurationService,
            new FakeBootStartupService(),
            controller);
        viewModel.HotKeyItems[0].Capture(HotKeyModifiers.Control, VirtualKey.F7);

        var saved = await viewModel.SaveAsync();

        Assert.IsFalse(saved);
        Assert.AreEqual(0, configurationService.SaveCount);
        StringAssert.Contains(viewModel.ErrorMessage, "已被占用");
        Assert.AreEqual(VirtualKey.F8, configuration.HotKeys.Bindings[0].Key);
    }

    [TestMethod]
    public async Task SaveAsync_WhenConfigurationSaveFails_RestoresPreviousHotKeys()
    {
        var configuration = new AppConfiguration();
        var configurationService = new FakeConfigurationService
        {
            SaveException = new IOException("配置不可写")
        };
        var controller = new FakeHotKeyController();
        var viewModel = CreateViewModel(
            configuration,
            configurationService,
            new FakeBootStartupService(),
            controller);
        viewModel.HotKeyItems[0].Capture(HotKeyModifiers.Control, VirtualKey.F7);

        var saved = await viewModel.SaveAsync();

        Assert.IsFalse(saved);
        Assert.HasCount(2, controller.Applied);
        Assert.AreEqual(VirtualKey.F7, controller.Applied[0][0].Key);
        Assert.AreEqual(VirtualKey.F8, controller.Applied[1][0].Key);
    }

    [TestMethod]
    public async Task SaveAsync_WithDuplicateHotKeys_ShowsSpecificValidationMessage()
    {
        var viewModel = CreateViewModel(
            new AppConfiguration(),
            new FakeConfigurationService(),
            new FakeBootStartupService());
        var first = viewModel.HotKeyItems[0].ToBinding();
        viewModel.HotKeyItems[1].Capture(first.Modifiers, first.Key!.Value);

        var saved = await viewModel.SaveAsync();

        Assert.IsFalse(saved);
        StringAssert.Contains(viewModel.ErrorMessage, "重复");
    }

    private static SettingsPageViewModel CreateViewModel(
        AppConfiguration configuration,
        IConfigurationService configurationService,
        IBootStartupService startupService,
        IHotKeyRegistrationController? hotKeyController = null) =>
        new(
            configuration,
            configurationService,
            startupService,
            new ResourceLocalizationService("zh-CN"),
            hotKeyController);

    private sealed class FakeHotKeyController : IHotKeyRegistrationController
    {
        public List<List<HotKeyBinding>> Applied { get; } = [];
        public Exception? ApplyException { get; init; }
        public IReadOnlyList<HotKeyBinding> CurrentBindings =>
            Applied.LastOrDefault() ?? [];
        public event EventHandler<HotKeyCommand>? CommandPressed
        {
            add { }
            remove { }
        }
        public void Initialize(IntPtr windowHandle, IReadOnlyCollection<HotKeyBinding> bindings) =>
            Apply(bindings);
        public void Apply(IReadOnlyCollection<HotKeyBinding> bindings)
        {
            Applied.Add(bindings.Select(binding => binding.Clone()).ToList());
            if (ApplyException is not null) throw ApplyException;
        }
        public bool ProcessMessage(int message, IntPtr parameter) => false;
        public void SetCaptureActive(bool isActive)
        {
        }
        public void Dispose()
        {
        }
    }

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

        public void SetRunAsAdmin(bool runAsAdmin) { }
    }
}
