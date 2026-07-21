using AutoFlow.Core.HotKeys;
using AutoFlow.Core.Input;

namespace AutoFlow.Windows.HotKeys;

internal sealed record HotKeyGesture(HotKeyModifiers Modifiers, VirtualKey Key);

internal sealed class HotKeyGestureDetector
{
    private HotKeyModifiers _modifiers;

    public HotKeyGesture? Process(VirtualKey key, bool isKeyDown)
    {
        if (TryGetModifier(key, out var modifier))
        {
            if (isKeyDown) _modifiers |= modifier;
            else _modifiers &= ~modifier;
            return null;
        }

        return isKeyDown && _modifiers != HotKeyModifiers.None
            ? new HotKeyGesture(_modifiers, key)
            : null;
    }

    public void Reset() => _modifiers = HotKeyModifiers.None;

    private static bool TryGetModifier(VirtualKey key, out HotKeyModifiers modifier)
    {
        modifier = key switch
        {
            VirtualKey.Control or VirtualKey.LeftControl or VirtualKey.RightControl =>
                HotKeyModifiers.Control,
            VirtualKey.Alt or VirtualKey.LeftAlt or VirtualKey.RightAlt => HotKeyModifiers.Alt,
            VirtualKey.Shift or VirtualKey.LeftShift or VirtualKey.RightShift => HotKeyModifiers.Shift,
            VirtualKey.LeftWindows or VirtualKey.RightWindows => HotKeyModifiers.Windows,
            _ => HotKeyModifiers.None
        };
        return modifier != HotKeyModifiers.None;
    }
}
