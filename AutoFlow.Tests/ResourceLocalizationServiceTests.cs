using AutoFlow.App.ViewModels;
using AutoFlow.App.Diagnostics;
using AutoFlow.Infrastructure.Localization;

namespace AutoFlow.Tests;

[TestClass]
public sealed class ResourceLocalizationServiceTests
{
    [TestMethod]
    public void Constructor_WhenZhCnRequested_LoadsChineseResources()
    {
        var service = new ResourceLocalizationService("zh-CN");

        Assert.IsFalse(service.UsedFallback);
        Assert.AreEqual("zh-CN", service.CurrentCultureName);
        Assert.AreEqual("首页", service.GetString("HomeTitle"));
    }

    [TestMethod]
    public void Constructor_WhenUnsupportedCultureRequested_FallsBackToChinese()
    {
        var service = new ResourceLocalizationService("fr-FR");

        Assert.IsTrue(service.UsedFallback);
        Assert.AreEqual("fr-FR", service.RequestedCultureName);
        Assert.AreEqual("zh-CN", service.CurrentCultureName);
        Assert.AreEqual("首页", service.GetString("HomeTitle"));
    }

    [TestMethod]
    public void GetString_WhenResourceKeyIsMissing_Throws()
    {
        var service = new ResourceLocalizationService("zh-CN");

        var exception = Assert.ThrowsExactly<InvalidOperationException>(
            () => service.GetString("MissingResourceKey"));

        StringAssert.Contains(exception.Message, "MissingResourceKey");
    }

    [TestMethod]
    public void MainViewModel_UsesLocalizedResources()
    {
        var service = new ResourceLocalizationService("zh-CN");

        var viewModel = new MainViewModel(service);

        Assert.AreEqual("桌面自动化工具", viewModel.AppSubtitle);
        Assert.AreEqual("基础工程已就绪", viewModel.FoundationReadyTitle);
        Assert.AreEqual("当前任务：无任务运行", viewModel.TaskStatus);
    }

    [TestMethod]
    public void InputTestViewModel_UsesLocalizedResources()
    {
        var service = new ResourceLocalizationService("zh-CN");

        var viewModel = new InputTestViewModel(service);

        Assert.AreEqual("键鼠输入安全测试", viewModel.Heading);
        Assert.AreEqual("运行鼠标测试", viewModel.RunMouseTestButton);
        Assert.AreEqual("预期文本：AB", viewModel.KeyboardTestPlaceholder);
    }

    [TestMethod]
    public void ExecutionTestViewModel_UsesLocalizedResources()
    {
        var service = new ResourceLocalizationService("zh-CN");

        var viewModel = new ExecutionTestViewModel(service);

        Assert.AreEqual("执行引擎安全诊断", viewModel.Heading);
        Assert.AreEqual("开始安全预设", viewModel.StartButton);
        Assert.IsFalse(viewModel.IsStepButtonFocusable);
        StringAssert.Contains(viewModel.ExpectedText, "通过");
    }

    [TestMethod]
    public void SupportedCultureNames_IncludesEnUs()
    {
        var service = new ResourceLocalizationService("zh-CN");

        CollectionAssert.Contains(service.SupportedCultureNames.ToList(), "en-US");
    }

    [TestMethod]
    public void SetCulture_WhenValidCulture_ChangesCurrentCultureName()
    {
        var service = new ResourceLocalizationService("zh-CN");

        service.SetCulture("en-US");

        Assert.AreEqual("en-US", service.CurrentCultureName);
        Assert.IsFalse(service.UsedFallback);
    }

    [TestMethod]
    public void SetCulture_WhenValidCulture_FiresCultureChangedEvent()
    {
        var service = new ResourceLocalizationService("zh-CN");
        var fired = false;
        service.CultureChanged += () => fired = true;

        service.SetCulture("en-US");

        Assert.IsTrue(fired);
    }

    [TestMethod]
    public void SetCulture_WhenSameCulture_DoesNotFireEvent()
    {
        var service = new ResourceLocalizationService("zh-CN");
        var fired = false;
        service.CultureChanged += () => fired = true;

        service.SetCulture("zh-CN");

        Assert.IsFalse(fired);
    }

    [TestMethod]
    public void SetCulture_AfterSwitch_GetStringReturnsNewLanguage()
    {
        var service = new ResourceLocalizationService("zh-CN");
        Assert.AreEqual("首页", service.GetString("HomeTitle"));

        service.SetCulture("en-US");

        Assert.AreEqual("Home", service.GetString("HomeTitle"));
    }

    [TestMethod]
    public void SetCulture_WhenUnsupportedCulture_Throws()
    {
        var service = new ResourceLocalizationService("zh-CN");

        Assert.ThrowsExactly<ArgumentException>(() => service.SetCulture("fr-FR"));
    }
}
