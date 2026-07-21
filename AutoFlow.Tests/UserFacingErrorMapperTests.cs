using AutoFlow.App.Notifications;
using AutoFlow.Core.Execution.Preflight;

namespace AutoFlow.Tests;

[TestClass]
public sealed class UserFacingErrorMapperTests
{
    [TestMethod]
    public void FromException_Win32Exception_HidesRawMessageFromSummary()
    {
        var error = new UserFacingErrorMapper().FromException(
            new System.ComponentModel.Win32Exception(5, "raw access denied"));

        Assert.AreEqual("Windows 操作失败", error.Title);
        Assert.DoesNotContain("raw access denied", error.Message);
        StringAssert.Contains(error.TechnicalDetails, "raw access denied");
    }

    [TestMethod]
    public void FromPreflight_UsesBlockingIssuesOnly()
    {
        var report = new ExecutionPreflightReport();
        report.Issues.Add(new(PreflightSeverity.Warning, "wait", "等待窗口"));
        report.Issues.Add(new(PreflightSeverity.Blocking, "invalid", "预设无效", "修正预设"));

        var error = new UserFacingErrorMapper().FromPreflight(report);

        StringAssert.Contains(error.Message, "预设无效");
        Assert.DoesNotContain("等待窗口", error.Message);
    }
}
