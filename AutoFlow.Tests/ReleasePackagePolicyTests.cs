using AutoFlow.Core.Product;

namespace AutoFlow.Tests;

[TestClass]
public sealed class ReleasePackagePolicyTests
{
    [TestMethod]
    public void Validate_WithRequiredFilesAndRuntime_HasNoIssues()
    {
        var files = new[]
        {
            "AutoFlow.App.exe",
            "AutoFlow.App.dll",
            "coreclr.dll",
            "使用说明.txt"
        };

        var issues = ReleasePackagePolicy.Validate(files);

        Assert.IsEmpty(issues);
    }

    [TestMethod]
    public void Validate_WithDebugTestsOrUserData_ReturnsAllIssues()
    {
        var files = new[]
        {
            "AutoFlow.App.exe",
            "AutoFlow.Tests.dll",
            "AutoFlow.App.pdb",
            "Config/appsettings.json",
            "Logs/private.log"
        };

        var issues = ReleasePackagePolicy.Validate(files);

        Assert.IsTrue(issues.Any(issue => issue.Contains("测试程序集", StringComparison.Ordinal)));
        Assert.IsTrue(issues.Any(issue => issue.Contains("调试符号", StringComparison.Ordinal)));
        Assert.IsTrue(issues.Any(issue => issue.Contains("用户数据", StringComparison.Ordinal)));
        Assert.IsTrue(issues.Any(issue => issue.Contains("自包含运行时", StringComparison.Ordinal)));
    }
}
