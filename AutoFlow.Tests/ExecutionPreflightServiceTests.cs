using AutoFlow.Core.Automation.Models;
using AutoFlow.Core.Execution.Preflight;

namespace AutoFlow.Tests;

[TestClass]
public sealed class ExecutionPreflightServiceTests
{
    private readonly ExecutionPreflightService _service = new();

    [TestMethod]
    public void Check_InvalidPresetAndActiveExecution_ReturnsBlockingIssues()
    {
        var preset = new AutomationPreset { Name = "", Actions = [] };

        var report = _service.Check(preset, new([], HasActiveExecution: true));

        Assert.IsTrue(report.IsBlocked);
        Assert.IsTrue(report.Issues.Any(issue => issue.Code == "preset-name-required"));
        Assert.IsTrue(report.Issues.Any(issue => issue.Code == "execution-already-active"));
    }

    [TestMethod]
    public void Check_MissingWindow_ReturnsRecoverableWarning()
    {
        var preset = AutomationPresetValidatorTests.CreatePreset(
            new DelayAction { Name = "等待", DurationMs = 100 });

        var report = _service.Check(preset, new([], IsWindowTargetUnavailable: true));

        Assert.IsFalse(report.IsBlocked);
        Assert.IsTrue(report.HasWarnings);
        Assert.IsTrue(report.Issues.Any(issue => issue.Code == "window-target-unavailable"));
    }

    [TestMethod]
    public void Check_HigherIntegrityTarget_ReturnsBlockingIssue()
    {
        var preset = AutomationPresetValidatorTests.CreatePreset(
            new DelayAction { Name = "等待", DurationMs = 100 });

        var report = _service.Check(preset, new([], HasHigherIntegrityTarget: true));

        Assert.IsTrue(report.IsBlocked);
        Assert.IsTrue(report.Issues.Any(issue => issue.Code == "target-higher-integrity"));
    }
}
