using AutoFlow.Core.Input;

namespace AutoFlow.Core.Automation.Models;

public sealed class KeyboardAction : AutomationAction
{
    public KeyboardOperation Operation { get; set; }

    public override ActionType Type => Operation switch
    {
        KeyboardOperation.KeyDown => ActionType.KeyboardKeyDown,
        KeyboardOperation.KeyUp => ActionType.KeyboardKeyUp,
        _ => throw new InvalidOperationException($"不支持的键盘操作：{Operation}。")
    };

    public VirtualKey Key { get; set; }
}
