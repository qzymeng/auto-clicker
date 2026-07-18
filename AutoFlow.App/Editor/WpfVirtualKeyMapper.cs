using System.Windows.Input;
using AutoFlow.Core.Input;

namespace AutoFlow.App.Editor;

public static class WpfVirtualKeyMapper
{
    public static bool TryMap(Key key, out VirtualKey virtualKey)
    {
        var virtualKeyCode = KeyInterop.VirtualKeyFromKey(key);

        if (virtualKeyCode is <= 0 or > ushort.MaxValue)
        {
            virtualKey = default;
            return false;
        }

        var candidate = (VirtualKey)(ushort)virtualKeyCode;

        if (!Enum.IsDefined(candidate))
        {
            virtualKey = default;
            return false;
        }

        virtualKey = candidate;
        return true;
    }
}
