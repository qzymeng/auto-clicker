using AutoFlow.Core.Automation.Models;
using AutoFlow.Core.Displays;

namespace AutoFlow.Core.Automation.Validation;

public sealed class AutomationPresetValidator
{
    public const string InfiniteGroupBlocksFollowingCode = "infinite-group-blocks-following";

    public AutomationValidationResult Validate(
        AutomationPreset preset,
        IReadOnlyList<DisplayMonitorSnapshot>? availableMonitors = null)
    {
        ArgumentNullException.ThrowIfNull(preset);
        var result = new AutomationValidationResult();

        if (string.IsNullOrWhiteSpace(preset.Name))
        {
            result.AddError("preset-name-required", "预设名称不能为空。");
        }

        if (preset.Actions is null)
        {
            result.AddError("preset-actions-required", "预设动作列表不能为空。");
            return result;
        }

        ValidateLoop(preset.Loop, "预设", null, result);
        ValidateTargetConfiguration(preset, availableMonitors, result);

        if (preset.Actions.Count == 0 && preset.Loop.Mode is LoopMode.Infinite or LoopMode.Duration)
        {
            result.AddError("empty-repeating-preset", "空预设不能使用无限或持续时间循环。");
        }

        var actionIds = new HashSet<Guid>();

        for (var index = 0; index < preset.Actions.Count; index++)
        {
            var action = preset.Actions[index];

            if (action is null)
            {
                result.AddError("action-null", $"第 {index + 1} 个动作为空。");
                continue;
            }

            if (!actionIds.Add(action.Id))
            {
                result.AddError("action-id-duplicate", $"动作 ID {action.Id} 重复。", action.Id);
            }

            ValidateAction(action, allowGroup: true, result);

            if (action is ActionGroup { Loop.Mode: LoopMode.Infinite } && index < preset.Actions.Count - 1)
            {
                result.AddWarning(
                    InfiniteGroupBlocksFollowingCode,
                    "无限循环分组之后仍有动作；后续动作只有在任务停止后才可能离开该分组。",
                    action.Id);
            }
        }

        return result;
    }

    private static void ValidateTargetConfiguration(
        AutomationPreset preset,
        IReadOnlyList<DisplayMonitorSnapshot>? availableMonitors,
        AutomationValidationResult result)
    {
        if (!Enum.IsDefined(preset.TargetMode))
        {
            result.AddError("target-mode-invalid", "目标模式无效。");
            return;
        }

        ValidateCoordinateSpaces(preset, result);
        ValidateMonitorAvailability(preset, availableMonitors, result);

        if (preset.TargetMode == TargetMode.GlobalScreen)
        {
            return;
        }

        if (preset.WindowTarget is null)
        {
            result.AddError("window-target-required", "窗口目标模式必须选择目标窗口。");
            return;
        }

        var target = preset.WindowTarget;
        if (string.IsNullOrWhiteSpace(target.ExecutablePath) &&
            string.IsNullOrWhiteSpace(target.ProcessName) &&
            string.IsNullOrWhiteSpace(target.WindowClassName) &&
            string.IsNullOrWhiteSpace(target.WindowTitle))
        {
            result.AddError(
                "window-target-identity-required",
                "窗口目标至少需要一个可持久化的识别特征。");
        }

        if (!Enum.IsDefined(target.TitleMatchMode))
        {
            result.AddError("window-title-match-invalid", "窗口标题匹配方式无效。");
        }

    }

    private static void ValidateCoordinateSpaces(
        AutomationPreset preset,
        AutomationValidationResult result)
    {
        var expectedSpace = preset.TargetMode == TargetMode.WindowBound
            ? CoordinateSpace.WindowClient
            : CoordinateSpace.Monitor;
        foreach (var (position, actionId) in EnumerateTargetPositions(preset.Actions))
        {
            if (position.CoordinateSpace != expectedSpace)
            {
                result.AddError(
                    "target-coordinate-space-mismatch",
                    expectedSpace == CoordinateSpace.WindowClient
                        ? "绑定窗口模式下，请重新选择动作位置以转换为客户区坐标。"
                        : "当前目标模式需要使用显示器坐标，请重新选择动作位置。",
                    actionId);
            }
        }
    }

    private static void ValidateMonitorAvailability(
        AutomationPreset preset,
        IReadOnlyList<DisplayMonitorSnapshot>? availableMonitors,
        AutomationValidationResult result)
    {
        if (availableMonitors is null || availableMonitors.Count == 0 ||
            preset.TargetMode == TargetMode.WindowBound)
        {
            return;
        }

        var missingNames = EnumerateTargetPositions(preset.Actions)
            .Where(pair => pair.Position.CoordinateSpace == CoordinateSpace.Monitor &&
                           !string.IsNullOrWhiteSpace(pair.Position.MonitorDeviceName))
            .Select(pair => (pair.Position.MonitorDeviceName, pair.ActionId))
            .Distinct()
            .Where(pair => !availableMonitors.Any(m =>
                string.Equals(m.DeviceName, pair.MonitorDeviceName, StringComparison.OrdinalIgnoreCase)))
            .ToArray();

        foreach (var (monitorName, actionId) in missingNames)
        {
            result.AddError(
                "monitor-not-available",
                $"显示器 '{monitorName}' 已不可用，请重新选择位置。",
                actionId);
        }
    }

    private static IEnumerable<(TargetPosition Position, Guid ActionId)> EnumerateTargetPositions(
        IEnumerable<AutomationAction> actions)
    {
        foreach (var action in actions)
        {
            if (action is MouseAction mouse)
            {
                if (RequiresWindowClientCoordinate(mouse) && mouse.Target is not null)
                {
                    yield return (mouse.Target, mouse.Id);
                }

                if (mouse.Operation == MouseOperation.Drag && mouse.EndTarget is not null)
                {
                    yield return (mouse.EndTarget, mouse.Id);
                }
            }
            else if (action is ActionGroup group)
            {
                foreach (var target in EnumerateTargetPositions(group.Actions))
                {
                    yield return target;
                }
            }
        }
    }

    private static bool RequiresWindowClientCoordinate(MouseAction mouse)
    {
        var isPositionSensitiveButtonOperation = mouse.Operation is
            MouseOperation.Click or MouseOperation.ButtonDown or MouseOperation.ButtonUp;
        var isLeftOrRightButton = mouse.Button is
            AutoFlow.Core.Input.AutomationMouseButton.Left or
            AutoFlow.Core.Input.AutomationMouseButton.Right;
        return mouse.Operation is MouseOperation.Move or MouseOperation.Drag ||
            isPositionSensitiveButtonOperation && isLeftOrRightButton;
    }

    private static void ValidateAction(
        AutomationAction action,
        bool allowGroup,
        AutomationValidationResult result)
    {
        if (string.IsNullOrWhiteSpace(action.Name))
        {
            result.AddError("action-name-required", "动作名称不能为空。", action.Id);
        }

        if (!Enum.IsDefined(action.Source))
        {
            result.AddError("action-source-invalid", "动作创建来源无效。", action.Id);
        }

        ValidateWait(action.BeforeWait, "执行前等待", action.Id, result);
        ValidateWait(action.AfterWait, "执行后等待", action.Id, result);
        ValidateFailurePolicy(action.FailurePolicy, action.Id, result);

        switch (action)
        {
            case MouseAction mouseAction:
                ValidateMouseAction(mouseAction, result);
                break;
            case KeyboardAction keyboardAction:
                ValidateKeyboardAction(keyboardAction, result);
                break;
            case TextInputAction textInputAction:
                if (string.IsNullOrEmpty(textInputAction.Text))
                {
                    result.AddError("text-input-empty", "文本输入内容不能为空。", action.Id);
                }

                break;
            case DelayAction delayAction:
                if (delayAction.DurationMs < 0)
                {
                    result.AddError("delay-negative", "延迟时间不能为负数。", action.Id);
                }

                break;
            case ActionGroup group:
                ValidateGroup(group, allowGroup, result);
                break;
            default:
                result.AddError("action-type-unsupported", $"不支持的动作模型：{action.GetType().Name}。", action.Id);
                break;
        }
    }

    private static void ValidateMouseAction(MouseAction action, AutomationValidationResult result)
    {
        if (!Enum.IsDefined(action.Operation))
        {
            result.AddError("mouse-operation-invalid", "鼠标操作类型无效。", action.Id);
            return;
        }

        if (!Enum.IsDefined(action.Button))
        {
            result.AddError("mouse-button-invalid", "鼠标按钮无效。", action.Id);
        }

        if (action.Operation is MouseOperation.Move or MouseOperation.Click or MouseOperation.Drag)
        {
            ValidateTarget(action.Target, "鼠标目标", action.Id, result);
        }

        if (action.Operation == MouseOperation.Drag)
        {
            ValidateTarget(action.EndTarget, "拖拽终点", action.Id, result);

            if (action.DragDurationMs < 0)
            {
                result.AddError("drag-duration-negative", "拖拽持续时间不能为负数。", action.Id);
            }
        }

        if (action.Operation == MouseOperation.Click && action.ClickCount is < 1 or > 100)
        {
            result.AddError("click-count-range", "点击次数必须在 1 到 100 之间。", action.Id);
        }

        if (action.Operation == MouseOperation.Wheel && action.WheelDelta == 0)
        {
            result.AddError("wheel-delta-zero", "滚轮增量不能为 0。", action.Id);
        }
    }

    private static void ValidateKeyboardAction(
        KeyboardAction action,
        AutomationValidationResult result)
    {
        if (!Enum.IsDefined(action.Operation))
        {
            result.AddError("keyboard-operation-invalid", "键盘操作类型无效。", action.Id);
        }

        if (!Enum.IsDefined(action.Key))
        {
            result.AddError("virtual-key-invalid", "虚拟键无效。", action.Id);
        }
    }

    private static void ValidateGroup(
        ActionGroup group,
        bool allowGroup,
        AutomationValidationResult result)
    {
        if (!allowGroup)
        {
            result.AddError("nested-group-not-supported", "动作分组内不能继续包含分组。", group.Id);
            return;
        }

        ValidateLoop(group.Loop, "动作分组", group.Id, result);

        if (group.Actions is null)
        {
            result.AddError("group-actions-required", "动作分组列表不能为空。", group.Id);
            return;
        }

        if (group.Actions.Count == 0 && group.Loop.Mode is LoopMode.Infinite or LoopMode.Duration)
        {
            result.AddError("empty-repeating-group", "空动作分组不能使用无限或持续时间循环。", group.Id);
        }

        foreach (var childAction in group.Actions)
        {
            if (childAction is null)
            {
                result.AddError("group-action-null", "动作分组包含空动作。", group.Id);
                continue;
            }

            ValidateAction(childAction, allowGroup: false, result);
        }
    }

    private static void ValidateTarget(
        TargetPosition? target,
        string label,
        Guid actionId,
        AutomationValidationResult result)
    {
        if (target is null)
        {
            result.AddError("target-required", $"{label}不能为空。", actionId);
            return;
        }

        if (!Enum.IsDefined(target.CoordinateSpace))
        {
            result.AddError("coordinate-space-invalid", $"{label}的坐标空间无效。", actionId);
        }
        else if (target.CoordinateSpace == CoordinateSpace.Monitor &&
                 string.IsNullOrWhiteSpace(target.MonitorDeviceName))
        {
            result.AddError("monitor-required", $"{label}必须指定显示器。", actionId);
        }

        if (target.RecordedWidth <= 0 || target.RecordedHeight <= 0)
        {
            result.AddError("recorded-size-invalid", $"{label}的录制分辨率无效。", actionId);
        }
        else if (target.X < 0 || target.X >= target.RecordedWidth ||
                 target.Y < 0 || target.Y >= target.RecordedHeight)
        {
            result.AddError("target-coordinate-range", $"{label}坐标超出录制显示器范围。", actionId);
        }

        if (target.DpiX == 0 || target.DpiY == 0)
        {
            result.AddError("target-dpi-invalid", $"{label}的 DPI 无效。", actionId);
        }
    }

    private static void ValidateWait(
        WaitConfiguration? wait,
        string label,
        Guid actionId,
        AutomationValidationResult result)
    {
        if (wait is null)
        {
            result.AddError("wait-required", $"{label}配置不能为空。", actionId);
            return;
        }

        if (!Enum.IsDefined(wait.Mode))
        {
            result.AddError("wait-mode-invalid", $"{label}模式无效。", actionId);
            return;
        }

        if (wait.Mode == WaitMode.Fixed && wait.DurationMs < 0)
        {
            result.AddError("wait-duration-negative", $"{label}时间不能为负数。", actionId);
        }

        if (wait.Mode == WaitMode.Fixed && wait.OriginalDurationMs < 0)
        {
            result.AddError("wait-original-duration-negative", $"{label}原始时间不能为负数。", actionId);
        }

        if (wait.Mode == WaitMode.Fixed && wait.DurationMs > 86_400_000)
        {
            result.AddError("wait-duration-too-long", $"{label}不能超过 24 小时。", actionId);
        }

        if (wait.Mode == WaitMode.Fixed && wait.OriginalDurationMs > 86_400_000)
        {
            result.AddError("wait-original-duration-too-long", $"{label}原始时间不能超过 24 小时。", actionId);
        }

        if (wait.Mode == WaitMode.Random &&
            (wait.MinimumMs < 0 || wait.MaximumMs < wait.MinimumMs))
        {
            result.AddError("wait-random-range", $"{label}随机范围无效。", actionId);
        }

        if (wait.Mode == WaitMode.Random && wait.MaximumMs > 86_400_000)
        {
            result.AddError("wait-random-too-long", $"{label}最大值不能超过 24 小时。", actionId);
        }
    }

    private static void ValidateFailurePolicy(
        FailurePolicy? policy,
        Guid actionId,
        AutomationValidationResult result)
    {
        if (policy is null)
        {
            result.AddError("failure-policy-required", "失败策略不能为空。", actionId);
            return;
        }

        if (!Enum.IsDefined(policy.Mode) || !Enum.IsDefined(policy.AfterRetryFailure))
        {
            result.AddError("failure-policy-invalid", "失败策略包含不支持的值。", actionId);
        }

        if (policy.Mode == FailureMode.Retry &&
            (policy.MaximumRetries is < 1 or > 100 || policy.RetryIntervalMs < 0))
        {
            result.AddError("retry-configuration-invalid", "重试次数必须为 1-100，且间隔不能为负数。", actionId);
        }
    }

    private static void ValidateLoop(
        LoopConfiguration? loop,
        string label,
        Guid? actionId,
        AutomationValidationResult result)
    {
        if (loop is null)
        {
            result.AddError("loop-required", $"{label}循环配置不能为空。", actionId);
            return;
        }

        if (!Enum.IsDefined(loop.Mode))
        {
            result.AddError("loop-mode-invalid", $"{label}循环模式无效。", actionId);
            return;
        }

        if (loop.Mode == LoopMode.FixedCount && loop.Count is < 1 or > 1_000_000)
        {
            result.AddError("loop-count-range", $"{label}循环次数必须在 1 到 1000000 之间。", actionId);
        }

        if (loop.Mode == LoopMode.Duration && loop.DurationMs <= 0)
        {
            result.AddError("loop-duration-invalid", $"{label}持续时间必须大于 0。", actionId);
        }
    }
}
