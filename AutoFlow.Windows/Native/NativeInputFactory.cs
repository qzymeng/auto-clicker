using AutoFlow.Core.Input;

namespace AutoFlow.Windows.Native;

internal static class NativeInputFactory
{
    public static NativeInput CreateMouse(
        MouseInputFlags flags,
        int x = 0,
        int y = 0,
        uint mouseData = 0)
    {
        return new NativeInput
        {
            Type = NativeInputType.Mouse,
            Data = new NativeInputUnion
            {
                Mouse = new NativeMouseInput
                {
                    X = x,
                    Y = y,
                    MouseData = mouseData,
                    Flags = flags,
                    ExtraInfo = InputInjectionMarker.Value
                }
            }
        };
    }

    public static NativeInput CreateKeyboard(VirtualKey key, bool isKeyUp)
    {
        var flags = isKeyUp ? KeyboardInputFlags.KeyUp : 0;

        if (RequiresExtendedKeyFlag(key))
        {
            flags |= KeyboardInputFlags.ExtendedKey;
        }

        return new NativeInput
        {
            Type = NativeInputType.Keyboard,
            Data = new NativeInputUnion
            {
                Keyboard = new NativeKeyboardInput
                {
                    VirtualKey = (ushort)key,
                    Flags = flags,
                    ExtraInfo = InputInjectionMarker.Value
                }
            }
        };
    }

    public static NativeInput CreateUnicode(char character, bool isKeyUp)
    {
        return new NativeInput
        {
            Type = NativeInputType.Keyboard,
            Data = new NativeInputUnion
            {
                Keyboard = new NativeKeyboardInput
                {
                    ScanCode = character,
                    Flags = KeyboardInputFlags.Unicode |
                        (isKeyUp ? KeyboardInputFlags.KeyUp : 0),
                    ExtraInfo = InputInjectionMarker.Value
                }
            }
        };
    }

    private static bool RequiresExtendedKeyFlag(VirtualKey key)
    {
        return key is
            VirtualKey.RightControl or
            VirtualKey.RightAlt or
            VirtualKey.LeftWindows or
            VirtualKey.RightWindows or
            VirtualKey.Applications or
            VirtualKey.Insert or
            VirtualKey.Delete or
            VirtualKey.Home or
            VirtualKey.End or
            VirtualKey.PageUp or
            VirtualKey.PageDown or
            VirtualKey.Left or
            VirtualKey.Up or
            VirtualKey.Right or
            VirtualKey.Down or
            VirtualKey.NumLock or
            VirtualKey.Divide or
            VirtualKey.PrintScreen;
    }
}
