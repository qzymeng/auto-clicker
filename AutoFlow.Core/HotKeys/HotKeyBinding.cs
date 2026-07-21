using AutoFlow.Core.Input;

namespace AutoFlow.Core.HotKeys;

public sealed class HotKeyBinding
{
    public HotKeyCommand Command { get; set; }

    public HotKeyModifiers Modifiers { get; set; }

    public VirtualKey? Key { get; set; }

    public bool IsEnabled => Key.HasValue;

    public HotKeyBinding Clone() => new()
    {
        Command = Command,
        Modifiers = Modifiers,
        Key = Key
    };

    public override string ToString()
    {
        if (!Key.HasValue)
        {
            return "未设置";
        }

        var parts = new List<string>(5);
        if (Modifiers.HasFlag(HotKeyModifiers.Control)) parts.Add("Ctrl");
        if (Modifiers.HasFlag(HotKeyModifiers.Alt)) parts.Add("Alt");
        if (Modifiers.HasFlag(HotKeyModifiers.Shift)) parts.Add("Shift");
        if (Modifiers.HasFlag(HotKeyModifiers.Windows)) parts.Add("Win");
        parts.Add(Key.Value.ToString());
        return string.Join("+", parts);
    }
}
