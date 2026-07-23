using AutoFlow.App.ViewModels;
using AutoFlow.Infrastructure.Localization;

namespace AutoFlow.Tests;

[TestClass]
public sealed class MainViewModelTests
{
    [TestMethod]
    public void Constructor_DefaultsToHomePage()
    {
        var viewModel = CreateViewModel();

        Assert.AreEqual("首页", viewModel.CurrentTitle);
        Assert.AreEqual("当前任务：无任务运行", viewModel.TaskStatus);
    }

    [TestMethod]
    public void SelectedNavigationItem_WhenChanged_UpdatesCurrentContent()
    {
        var viewModel = CreateViewModel();

        viewModel.SelectedNavigationItem = viewModel.NavigationItems[1];

        Assert.AreEqual("预设", viewModel.CurrentTitle);
        StringAssert.Contains(viewModel.CurrentDescription, "后续步骤实现");
    }

    [TestMethod]
    public void SelectedNavigationItem_WhenSettingsSelected_ShowsSettingsPage()
    {
        var settingsWorkspace = new AutoFlow.App.Settings.SettingsPageViewModel(
            new AutoFlow.Core.Configuration.AppConfiguration(),
            new StubConfigurationService(),
            new StubBootStartupService(),
            new ResourceLocalizationService("zh-CN"));
        var viewModel = new MainViewModel(
            new ResourceLocalizationService("zh-CN"),
            settingsWorkspace: settingsWorkspace);

        viewModel.SelectedNavigationItem = viewModel.NavigationItems[4];

        Assert.IsTrue(viewModel.IsSettingsVisible);
        Assert.IsFalse(viewModel.IsOverviewVisible);
    }

    private static MainViewModel CreateViewModel()
    {
        return new MainViewModel(new ResourceLocalizationService("zh-CN"));
    }

    private sealed class StubConfigurationService : AutoFlow.Core.Configuration.IConfigurationService
    {
        public string ConfigurationPath => string.Empty;

        public Task<AutoFlow.Core.Configuration.ConfigurationLoadResult> LoadAsync(
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task SaveAsync(
            AutoFlow.Core.Configuration.AppConfiguration configuration,
            CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class StubBootStartupService : AutoFlow.Core.Scheduling.IBootStartupService
    {
        public bool IsRegistered() => false;

        public void Register() { }

        public void Unregister() { }

        public void SetRunAsAdmin(bool runAsAdmin) { }
    }
}
