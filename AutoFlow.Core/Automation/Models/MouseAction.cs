using AutoFlow.Core.Input;

namespace AutoFlow.Core.Automation.Models;

public sealed class MouseAction : AutomationAction
{
    public MouseOperation Operation { get; set; }

    public override ActionType Type => Operation switch
    {
        MouseOperation.Move => ActionType.MouseMove,
        MouseOperation.Click => ActionType.MouseClick,
        MouseOperation.ButtonDown => ActionType.MouseButtonDown,
        MouseOperation.ButtonUp => ActionType.MouseButtonUp,
        MouseOperation.Drag => ActionType.MouseDrag,
        MouseOperation.Wheel => ActionType.MouseWheel,
        _ => throw new InvalidOperationException($"不支持的鼠标操作：{Operation}。")
    };

    public AutomationMouseButton Button { get; set; } = AutomationMouseButton.Left;

    public int ClickCount { get; set; } = 1;

    public int WheelDelta { get; set; } = 120;

    public int DragDurationMs { get; set; }

    public TargetPosition? Target { get; set; }

    public TargetPosition? EndTarget { get; set; }
}
