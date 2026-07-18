using AutoFlow.Core.Automation.Models;
using AutoFlow.Core.Automation.Validation;
using AutoFlow.Core.Input;

namespace AutoFlow.Tests;

[TestClass]
public sealed class AutomationPresetValidatorTests
{
    private readonly AutomationPresetValidator _validator = new();

    [TestMethod]
    public void Validate_WithValidActions_ReturnsNoErrors()
    {
        var preset = CreatePreset(
            new MouseAction
            {
                Name = "点击",
                Operation = MouseOperation.Click,
                Button = AutomationMouseButton.Left,
                Target = CreateTarget()
            },
            new DelayAction { Name = "等待", DurationMs = 100 });

        var result = _validator.Validate(preset);

        Assert.IsFalse(result.HasErrors);
    }

    [TestMethod]
    public void Validate_WithNestedGroup_ReturnsBlockingError()
    {
        var nestedGroup = new ActionGroup { Name = "内部组" };
        var preset = CreatePreset(
            new ActionGroup
            {
                Name = "外部组",
                Actions = [nestedGroup]
            });

        var result = _validator.Validate(preset);

        Assert.IsTrue(result.Issues.Any(issue => issue.Code == "nested-group-not-supported"));
    }

    [TestMethod]
    public void Validate_WithInfiniteGroupBeforeAnotherAction_ReturnsWarning()
    {
        var preset = CreatePreset(
            new ActionGroup
            {
                Name = "无限组",
                Loop = new LoopConfiguration { Mode = LoopMode.Infinite },
                Actions = [new DelayAction { Name = "等待", DurationMs = 1 }]
            },
            new DelayAction { Name = "后续动作", DurationMs = 1 });

        var result = _validator.Validate(preset);

        var warning = result.Issues.Single(
            issue => issue.Code == AutomationPresetValidator.InfiniteGroupBlocksFollowingCode);
        Assert.AreEqual(ValidationSeverity.Warning, warning.Severity);
    }

    [TestMethod]
    public void Validate_WithOutOfRangeTarget_ReturnsError()
    {
        var target = CreateTarget();
        target.X = target.RecordedWidth;
        var preset = CreatePreset(
            new MouseAction
            {
                Name = "移动",
                Operation = MouseOperation.Move,
                Target = target
            });

        var result = _validator.Validate(preset);

        Assert.IsTrue(result.Issues.Any(issue => issue.Code == "target-coordinate-range"));
    }

    [TestMethod]
    public void Validate_WindowModeWithoutTarget_ReturnsError()
    {
        var preset = CreatePreset(new DelayAction { Name = "等待", DurationMs = 1 });
        preset.TargetMode = TargetMode.WindowPresent;

        var result = _validator.Validate(preset);

        Assert.IsTrue(result.Issues.Any(issue => issue.Code == "window-target-required"));
    }

    [TestMethod]
    public void Validate_WindowTargetWithoutStableIdentity_ReturnsError()
    {
        var preset = CreatePreset(new DelayAction { Name = "等待", DurationMs = 1 });
        preset.TargetMode = TargetMode.WindowBound;
        preset.WindowTarget = new WindowTargetDefinition { WindowTitle = "   " };

        var result = _validator.Validate(preset);

        Assert.IsTrue(result.Issues.Any(issue => issue.Code == "window-target-identity-required"));
    }

    [TestMethod]
    public void Validate_WindowBoundWheel_DoesNotRequireClientCoordinate()
    {
        var wheel = new MouseAction
        {
            Name = "滚轮",
            Operation = MouseOperation.Wheel,
            WheelDelta = 120,
            Target = CreateTarget()
        };
        var preset = CreatePreset(wheel);
        preset.TargetMode = TargetMode.WindowBound;
        preset.WindowTarget = new WindowTargetDefinition { ProcessName = "notepad" };

        var result = _validator.Validate(preset);

        Assert.IsFalse(result.Issues.Any(issue =>
            issue.Code == "target-coordinate-space-mismatch"));
    }

    internal static AutomationPreset CreatePreset(params AutomationAction[] actions)
    {
        return new AutomationPreset
        {
            Name = "测试预设",
            Actions = [.. actions]
        };
    }

    private static TargetPosition CreateTarget()
    {
        return new TargetPosition
        {
            MonitorDeviceName = @"\\.\DISPLAY1",
            X = 100,
            Y = 100,
            RecordedWidth = 1920,
            RecordedHeight = 1080,
            DpiX = 96,
            DpiY = 96
        };
    }
}
