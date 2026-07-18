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

    private static MainViewModel CreateViewModel()
    {
        return new MainViewModel(new ResourceLocalizationService("zh-CN"));
    }
}
