using AutoFlow.Core.Automation.Models;
using AutoFlow.Core.Configuration;
using AutoFlow.Core.Displays;
using AutoFlow.Core.Input;
using AutomationMouseAction = AutoFlow.Core.Automation.Models.MouseAction;

namespace AutoFlow.Core.Recording;

public sealed class RecordingConverter
{
    private const int DragThresholdPixels = 4;

    public IReadOnlyList<AutomationAction> Convert(
        IReadOnlyList<RawInputEvent> events,
        RecordingOptions options,
        IReadOnlyList<DisplayMonitorSnapshot> monitors)
    {
        ArgumentNullException.ThrowIfNull(events);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(monitors);

        if (!Enum.IsDefined(options.Mode))
        {
            throw new ArgumentOutOfRangeException(nameof(options), "录制模式无效。");
        }

        _ = MouseSamplingPolicy.GetMinimumIntervalMs(options.Precision);
        var filtered = FilterEvents(events);
        ValidateOrder(filtered);

        var timedActions = options.Mode == RecordingMode.FullTrajectory
            ? ConvertFullTrajectory(filtered, options.Precision, monitors)
            : ConvertKeyPositions(filtered, monitors);
        ApplyNamesAndWaits(timedActions);
        return timedActions.Select(item => item.Action).ToArray();
    }

    private static List<TimedAction> ConvertFullTrajectory(
        IReadOnlyList<RawInputEvent> events,
        RecordingPrecision precision,
        IReadOnlyList<DisplayMonitorSnapshot> monitors)
    {
        var minimumMoveInterval = MouseSamplingPolicy.GetMinimumIntervalMs(precision);
        long? lastMoveTimestamp = null;
        var result = new List<TimedAction>();

        foreach (var input in events)
        {
            if (input.Kind == RawInputEventKind.MouseMove &&
                lastMoveTimestamp is not null &&
                input.TimestampMilliseconds - lastMoveTimestamp < minimumMoveInterval)
            {
                continue;
            }

            if (input.Kind == RawInputEventKind.MouseMove)
            {
                lastMoveTimestamp = input.TimestampMilliseconds;
            }

            result.Add(new TimedAction(
                CreateAction(input, monitors),
                input.TimestampMilliseconds,
                input.TimestampMilliseconds));
        }

        return result;
    }

    private static List<TimedAction> ConvertKeyPositions(
        IReadOnlyList<RawInputEvent> events,
        IReadOnlyList<DisplayMonitorSnapshot> monitors)
    {
        var result = new List<TimedAction>();
        var consumed = new bool[events.Count];

        for (var index = 0; index < events.Count; index++)
        {
            if (consumed[index])
            {
                continue;
            }

            var input = events[index];

            if (input.Kind == RawInputEventKind.MouseMove)
            {
                continue;
            }

            if (input.Kind == RawInputEventKind.MouseButtonDown &&
                TryFindCollapsibleMouseUp(events, index, out var upIndex))
            {
                var mouseUp = events[upIndex];
                consumed[upIndex] = true;
                var action = CreateClickOrDrag(input, mouseUp, monitors);
                result.Add(new TimedAction(
                    action,
                    input.TimestampMilliseconds,
                    mouseUp.TimestampMilliseconds));
                continue;
            }

            result.Add(new TimedAction(
                CreateAction(input, monitors),
                input.TimestampMilliseconds,
                input.TimestampMilliseconds));
        }

        return result;
    }

    private static bool TryFindCollapsibleMouseUp(
        IReadOnlyList<RawInputEvent> events,
        int downIndex,
        out int upIndex)
    {
        var mouseDown = events[downIndex];

        for (var index = downIndex + 1; index < events.Count; index++)
        {
            var candidate = events[index];

            if (candidate.Kind == RawInputEventKind.MouseMove)
            {
                continue;
            }

            if (candidate.Kind == RawInputEventKind.MouseButtonUp &&
                candidate.MouseButton == mouseDown.MouseButton)
            {
                upIndex = index;
                return true;
            }

            break;
        }

        upIndex = -1;
        return false;
    }

    private static AutomationAction CreateClickOrDrag(
        RawInputEvent mouseDown,
        RawInputEvent mouseUp,
        IReadOnlyList<DisplayMonitorSnapshot> monitors)
    {
        var deltaX = mouseUp.ScreenX - mouseDown.ScreenX;
        var deltaY = mouseUp.ScreenY - mouseDown.ScreenY;
        var isDrag = (long)deltaX * deltaX + (long)deltaY * deltaY >=
            DragThresholdPixels * DragThresholdPixels;

        return new AutomationMouseAction
        {
            Source = ActionSource.Recording,
            Operation = isDrag ? MouseOperation.Drag : MouseOperation.Click,
            Button = mouseDown.MouseButton!.Value,
            ClickCount = 1,
            Target = CreateTarget(mouseDown, monitors),
            EndTarget = isDrag ? CreateTarget(mouseUp, monitors) : null,
            DragDurationMs = isDrag
                ? checked((int)(mouseUp.TimestampMilliseconds - mouseDown.TimestampMilliseconds))
                : 0
        };
    }

    private static AutomationAction CreateAction(
        RawInputEvent input,
        IReadOnlyList<DisplayMonitorSnapshot> monitors)
    {
        return input.Kind switch
        {
            RawInputEventKind.MouseMove => CreateMouseAction(input, MouseOperation.Move, monitors),
            RawInputEventKind.MouseButtonDown => CreateMouseAction(input, MouseOperation.ButtonDown, monitors),
            RawInputEventKind.MouseButtonUp => CreateMouseAction(input, MouseOperation.ButtonUp, monitors),
            RawInputEventKind.MouseWheel => CreateMouseAction(input, MouseOperation.Wheel, monitors),
            RawInputEventKind.KeyDown => CreateKeyboardAction(input, KeyboardOperation.KeyDown),
            RawInputEventKind.KeyUp => CreateKeyboardAction(input, KeyboardOperation.KeyUp),
            _ => throw new ArgumentOutOfRangeException(nameof(input), input.Kind, null)
        };
    }

    private static AutomationMouseAction CreateMouseAction(
        RawInputEvent input,
        MouseOperation operation,
        IReadOnlyList<DisplayMonitorSnapshot> monitors)
    {
        return new AutomationMouseAction
        {
            Source = ActionSource.Recording,
            Operation = operation,
            Button = input.MouseButton ?? AutomationMouseButton.Left,
            WheelDelta = input.WheelDelta,
            Target = operation == MouseOperation.Wheel
                ? null
                : CreateTarget(input, monitors)
        };
    }

    private static KeyboardAction CreateKeyboardAction(
        RawInputEvent input,
        KeyboardOperation operation)
    {
        return new KeyboardAction
        {
            Source = ActionSource.Recording,
            Operation = operation,
            Key = input.Key ?? throw new InvalidOperationException("键盘原始事件缺少虚拟键。")
        };
    }

    private static TargetPosition CreateTarget(
        RawInputEvent input,
        IReadOnlyList<DisplayMonitorSnapshot> monitors)
    {
        var monitor = monitors.FirstOrDefault(
            candidate => candidate.Contains(input.ScreenX, input.ScreenY))
            ?? throw new InvalidOperationException(
                $"录制坐标 ({input.ScreenX}, {input.ScreenY}) 不属于任何显示器。");
        return monitor.CreateTargetPosition(input.ScreenX, input.ScreenY);
    }

    private static void ApplyNamesAndWaits(IReadOnlyList<TimedAction> actions)
    {
        var counters = new Dictionary<string, int>(StringComparer.Ordinal);
        long? previousEnd = null;

        foreach (var item in actions)
        {
            var baseName = GetBaseName(item.Action);
            counters.TryGetValue(baseName, out var number);
            number++;
            counters[baseName] = number;
            item.Action.Name = $"{baseName} {number}";

            if (previousEnd is not null)
            {
                var delay = checked((int)Math.Max(0, item.StartMilliseconds - previousEnd.Value));

                if (delay > 0)
                {
                    item.Action.BeforeWait = new WaitConfiguration
                    {
                        Mode = WaitMode.Fixed,
                        OriginalDurationMs = delay,
                        DurationMs = delay
                    };
                }
            }

            previousEnd = item.EndMilliseconds;
        }
    }

    private static string GetBaseName(AutomationAction action)
    {
        return action switch
        {
            AutomationMouseAction { Operation: MouseOperation.Move } => "录制鼠标移动",
            AutomationMouseAction { Operation: MouseOperation.Click } => "录制鼠标点击",
            AutomationMouseAction { Operation: MouseOperation.ButtonDown } => "录制鼠标按下",
            AutomationMouseAction { Operation: MouseOperation.ButtonUp } => "录制鼠标释放",
            AutomationMouseAction { Operation: MouseOperation.Drag } => "录制鼠标拖拽",
            AutomationMouseAction { Operation: MouseOperation.Wheel } => "录制鼠标滚轮",
            KeyboardAction { Operation: KeyboardOperation.KeyDown } => "录制按键按下",
            KeyboardAction { Operation: KeyboardOperation.KeyUp } => "录制按键释放",
            _ => "录制动作"
        };
    }

    private static void ValidateOrder(IReadOnlyList<RawInputEvent> events)
    {
        for (var index = 0; index < events.Count; index++)
        {
            if (events[index].TimestampMilliseconds < 0 ||
                index > 0 && events[index].TimestampMilliseconds < events[index - 1].TimestampMilliseconds)
            {
                throw new ArgumentException("原始录制事件必须按非递减时间顺序排列。", nameof(events));
            }
        }
    }

    private static RawInputEvent[] FilterEvents(IReadOnlyList<RawInputEvent> events)
    {
        var stopTimestamp = events
            .Where(input => input.IsStopShortcutEvent)
            .Select(input => (long?)input.TimestampMilliseconds)
            .FirstOrDefault();

        return events
            .Where(input => !input.IsInjected && !input.IsAutoFlowInjected)
            .Where(input => !input.IsStopShortcutEvent)
            .Where(input => stopTimestamp is null ||
                !IsStopShortcutModifier(input) ||
                input.TimestampMilliseconds < stopTimestamp.Value - 2_000 ||
                input.TimestampMilliseconds > stopTimestamp.Value)
            .ToArray();
    }

    private static bool IsStopShortcutModifier(RawInputEvent input)
    {
        return (input.Kind is RawInputEventKind.KeyDown or RawInputEventKind.KeyUp) &&
            (input.IsStopShortcutEvent || input.Key is
                VirtualKey.LeftControl or VirtualKey.RightControl or
                VirtualKey.LeftAlt or VirtualKey.RightAlt or
                VirtualKey.LeftShift or VirtualKey.RightShift or
                VirtualKey.LeftWindows or VirtualKey.RightWindows);
    }

    private sealed record TimedAction(
        AutomationAction Action,
        long StartMilliseconds,
        long EndMilliseconds);
}
