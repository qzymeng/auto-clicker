using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using AutoFlow.Core.Input;
using AutoFlow.Core.Recording;
using AutoFlow.Core.HotKeys;
using AutoFlow.Windows.Native;

namespace AutoFlow.Windows.Recording;

internal sealed class LowLevelInputHookService : IRawInputSource
{
    private const int KeyboardHookType = 13;
    private const int MouseHookType = 14;
    private const int WmKeyDown = 0x0100;
    private const int WmKeyUp = 0x0101;
    private const int WmSysKeyDown = 0x0104;
    private const int WmSysKeyUp = 0x0105;
    private const int WmMouseMove = 0x0200;
    private const int WmLeftButtonDown = 0x0201;
    private const int WmLeftButtonUp = 0x0202;
    private const int WmRightButtonDown = 0x0204;
    private const int WmRightButtonUp = 0x0205;
    private const int WmMiddleButtonDown = 0x0207;
    private const int WmMiddleButtonUp = 0x0208;
    private const int WmMouseWheel = 0x020A;
    private const int WmXButtonDown = 0x020B;
    private const int WmXButtonUp = 0x020C;
    private const uint InjectedMouseFlag = 0x00000001;
    private const uint InjectedKeyboardFlag = 0x00000010;
    private const uint ExtendedKeyboardFlag = 0x00000001;

    private readonly NativeHookCallback _keyboardCallback;
    private readonly NativeHookCallback _mouseCallback;
    private readonly HashSet<VirtualKey> _pressedModifiers = [];
    private readonly HotKeyBinding? _stopBinding;
    private IntPtr _keyboardHook;
    private IntPtr _mouseHook;
    private long _startedTimestamp;
    private bool _running;

    public LowLevelInputHookService(HotKeyBinding? stopBinding = null)
    {
        _stopBinding = stopBinding?.Clone();
        _keyboardCallback = OnKeyboardHook;
        _mouseCallback = OnMouseHook;
    }

    public event EventHandler<RawInputEvent>? InputReceived;

    public event EventHandler? StopShortcutPressed;

    public IntPtr IgnoredWindowHandle { get; set; }

    public void Start()
    {
        if (_running)
        {
            throw new InvalidOperationException("低级输入 Hook 已经启动。");
        }

        var moduleHandle = NativeMethods.GetModuleHandle(null);
        _startedTimestamp = Stopwatch.GetTimestamp();
        _pressedModifiers.Clear();
        _mouseHook = NativeMethods.SetWindowsHookEx(
            MouseHookType,
            _mouseCallback,
            moduleHandle,
            0);

        if (_mouseHook == IntPtr.Zero)
        {
            throw new Win32Exception(Marshal.GetLastWin32Error(), "安装鼠标低级 Hook 失败。");
        }

        _keyboardHook = NativeMethods.SetWindowsHookEx(
            KeyboardHookType,
            _keyboardCallback,
            moduleHandle,
            0);

        if (_keyboardHook == IntPtr.Zero)
        {
            var error = Marshal.GetLastWin32Error();
            Unhook(ref _mouseHook);
            throw new Win32Exception(error, "安装键盘低级 Hook 失败。");
        }

        _running = true;
    }

    public void Stop()
    {
        _running = false;
        Unhook(ref _keyboardHook);
        Unhook(ref _mouseHook);
        _pressedModifiers.Clear();
    }

    public void Dispose()
    {
        Stop();
    }

    private IntPtr OnMouseHook(int code, IntPtr message, IntPtr dataPointer)
    {
        if (code >= 0 && _running && TryMapMouseEvent(message.ToInt32(), out var kind, out var button))
        {
            var data = Marshal.PtrToStructure<NativeMouseHookData>(dataPointer);
            if (IgnoredWindowHandle != IntPtr.Zero &&
                NativeMethods.WindowFromPoint(data.Point) == IgnoredWindowHandle)
            {
                return NativeMethods.CallNextHookEx(_mouseHook, code, message, dataPointer);
            }

            var isInjected = (data.Flags & InjectedMouseFlag) != 0;
            var isAutoFlowInjected = data.ExtraInfo == InputInjectionMarker.Value;
            var timestamp = GetElapsedMilliseconds();
            RawInputEvent input = kind switch
            {
                RawInputEventKind.MouseMove => RawInputEvent.MouseMove(
                    timestamp,
                    data.Point.X,
                    data.Point.Y,
                    isInjected,
                    isAutoFlowInjected),
                RawInputEventKind.MouseButtonDown => RawInputEvent.MouseButtonDown(
                    timestamp,
                    data.Point.X,
                    data.Point.Y,
                    button ?? ReadXButton(data.MouseData),
                    isInjected,
                    isAutoFlowInjected),
                RawInputEventKind.MouseButtonUp => RawInputEvent.MouseButtonUp(
                    timestamp,
                    data.Point.X,
                    data.Point.Y,
                    button ?? ReadXButton(data.MouseData),
                    isInjected,
                    isAutoFlowInjected),
                RawInputEventKind.MouseWheel => RawInputEvent.MouseWheel(
                    timestamp,
                    data.Point.X,
                    data.Point.Y,
                    unchecked((short)(data.MouseData >> 16)),
                    isInjected,
                    isAutoFlowInjected),
                _ => throw new InvalidOperationException("不支持的鼠标 Hook 事件。")
            };
            InputReceived?.Invoke(this, input);
        }

        return NativeMethods.CallNextHookEx(_mouseHook, code, message, dataPointer);
    }

    private IntPtr OnKeyboardHook(int code, IntPtr message, IntPtr dataPointer)
    {
        if (code >= 0 && _running && TryMapKeyboardKind(message.ToInt32(), out var kind))
        {
            var data = Marshal.PtrToStructure<NativeKeyboardHookData>(dataPointer);
            var key = MapVirtualKey(data.VirtualKey, data.ScanCode, data.Flags);

            if (key is not null)
            {
                UpdateModifiers(kind, key.Value);
                var isStopShortcut = kind == RawInputEventKind.KeyDown &&
                    MatchesStopShortcut(key.Value);
                var isInjected = (data.Flags & InjectedKeyboardFlag) != 0;
                var isAutoFlowInjected = data.ExtraInfo == InputInjectionMarker.Value;
                var timestamp = GetElapsedMilliseconds();
                var input = kind == RawInputEventKind.KeyDown
                    ? RawInputEvent.KeyDown(
                        timestamp,
                        key.Value,
                        isInjected,
                        isAutoFlowInjected,
                        isStopShortcut)
                    : RawInputEvent.KeyUp(
                        timestamp,
                        key.Value,
                        isInjected,
                        isAutoFlowInjected,
                        isStopShortcut);
                InputReceived?.Invoke(this, input);

                if (isStopShortcut)
                {
                    StopShortcutPressed?.Invoke(this, EventArgs.Empty);
                }
            }
        }

        return NativeMethods.CallNextHookEx(_keyboardHook, code, message, dataPointer);
    }

    private long GetElapsedMilliseconds()
    {
        return Convert.ToInt64(Stopwatch.GetElapsedTime(_startedTimestamp).TotalMilliseconds);
    }

    private void UpdateModifiers(RawInputEventKind kind, VirtualKey key)
    {
        if (!IsModifier(key))
        {
            return;
        }

        if (kind == RawInputEventKind.KeyDown)
        {
            _pressedModifiers.Add(key);
        }
        else
        {
            _pressedModifiers.Remove(key);
        }
    }

    private bool MatchesStopShortcut(VirtualKey key)
    {
        if (_stopBinding?.Key != key)
        {
            return false;
        }

        var actual = HotKeyModifiers.None;
        if (_pressedModifiers.Any(value => value is VirtualKey.LeftControl or VirtualKey.RightControl))
            actual |= HotKeyModifiers.Control;
        if (_pressedModifiers.Any(value => value is VirtualKey.LeftAlt or VirtualKey.RightAlt))
            actual |= HotKeyModifiers.Alt;
        if (_pressedModifiers.Any(value => value is VirtualKey.LeftShift or VirtualKey.RightShift))
            actual |= HotKeyModifiers.Shift;
        if (_pressedModifiers.Any(value => value is VirtualKey.LeftWindows or VirtualKey.RightWindows))
            actual |= HotKeyModifiers.Windows;
        return actual == _stopBinding.Modifiers;
    }

    private static bool IsModifier(VirtualKey key)
    {
        return key is VirtualKey.LeftControl or VirtualKey.RightControl or
            VirtualKey.LeftAlt or VirtualKey.RightAlt or
            VirtualKey.LeftShift or VirtualKey.RightShift or
            VirtualKey.LeftWindows or VirtualKey.RightWindows;
    }

    private static VirtualKey? MapVirtualKey(uint virtualKey, uint scanCode, uint flags)
    {
        var mapped = virtualKey switch
        {
            0x10 => scanCode == 0x36 ? VirtualKey.RightShift : VirtualKey.LeftShift,
            0x11 => (flags & ExtendedKeyboardFlag) != 0
                ? VirtualKey.RightControl
                : VirtualKey.LeftControl,
            0x12 => (flags & ExtendedKeyboardFlag) != 0
                ? VirtualKey.RightAlt
                : VirtualKey.LeftAlt,
            _ => (VirtualKey)virtualKey
        };
        return Enum.IsDefined(mapped) ? mapped : null;
    }

    private static bool TryMapKeyboardKind(int message, out RawInputEventKind kind)
    {
        kind = message switch
        {
            WmKeyDown or WmSysKeyDown => RawInputEventKind.KeyDown,
            WmKeyUp or WmSysKeyUp => RawInputEventKind.KeyUp,
            _ => default
        };
        return message is WmKeyDown or WmSysKeyDown or WmKeyUp or WmSysKeyUp;
    }

    private static bool TryMapMouseEvent(
        int message,
        out RawInputEventKind kind,
        out AutomationMouseButton? button)
    {
        kind = message switch
        {
            WmMouseMove => RawInputEventKind.MouseMove,
            WmLeftButtonDown or WmRightButtonDown or WmMiddleButtonDown or WmXButtonDown =>
                RawInputEventKind.MouseButtonDown,
            WmLeftButtonUp or WmRightButtonUp or WmMiddleButtonUp or WmXButtonUp =>
                RawInputEventKind.MouseButtonUp,
            WmMouseWheel => RawInputEventKind.MouseWheel,
            _ => default
        };
        button = message switch
        {
            WmLeftButtonDown or WmLeftButtonUp => AutomationMouseButton.Left,
            WmRightButtonDown or WmRightButtonUp => AutomationMouseButton.Right,
            WmMiddleButtonDown or WmMiddleButtonUp => AutomationMouseButton.Middle,
            _ => null
        };
        return message is WmMouseMove or WmLeftButtonDown or WmLeftButtonUp or
            WmRightButtonDown or WmRightButtonUp or WmMiddleButtonDown or WmMiddleButtonUp or
            WmMouseWheel or WmXButtonDown or WmXButtonUp;
    }

    private static AutomationMouseButton ReadXButton(uint mouseData)
    {
        return (mouseData >> 16) == 1
            ? AutomationMouseButton.XButton1
            : AutomationMouseButton.XButton2;
    }

    private static void Unhook(ref IntPtr handle)
    {
        if (handle == IntPtr.Zero)
        {
            return;
        }

        NativeMethods.UnhookWindowsHookEx(handle);
        handle = IntPtr.Zero;
    }
}
