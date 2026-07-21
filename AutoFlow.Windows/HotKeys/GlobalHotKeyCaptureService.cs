using System.ComponentModel;
using System.Runtime.InteropServices;
using AutoFlow.Core.HotKeys;
using AutoFlow.Core.Input;
using AutoFlow.Windows.Native;

namespace AutoFlow.Windows.HotKeys;

public sealed class HotKeyGestureEventArgs(
    HotKeyModifiers modifiers,
    VirtualKey key) : EventArgs
{
    public HotKeyModifiers Modifiers { get; } = modifiers;
    public VirtualKey Key { get; } = key;
}

public sealed class GlobalHotKeyCaptureService : IDisposable
{
    private const int KeyboardHookType = 13;
    private const int WmKeyDown = 0x0100;
    private const int WmKeyUp = 0x0101;
    private const int WmSysKeyDown = 0x0104;
    private const int WmSysKeyUp = 0x0105;
    private readonly NativeHookCallback _callback;
    private readonly HotKeyGestureDetector _detector = new();
    private IntPtr _hook;

    public GlobalHotKeyCaptureService()
    {
        _callback = OnKeyboardHook;
    }

    public event EventHandler<HotKeyGestureEventArgs>? GestureCaptured;

    public void Start()
    {
        if (_hook != IntPtr.Zero) return;
        _detector.Reset();
        _hook = NativeMethods.SetWindowsHookEx(
            KeyboardHookType,
            _callback,
            NativeMethods.GetModuleHandle(null),
            0);
        if (_hook == IntPtr.Zero)
        {
            throw new Win32Exception(Marshal.GetLastWin32Error(), "启动快捷键捕获失败。");
        }
    }

    public void Stop()
    {
        if (_hook == IntPtr.Zero) return;
        NativeMethods.UnhookWindowsHookEx(_hook);
        _hook = IntPtr.Zero;
        _detector.Reset();
    }

    public void Dispose() => Stop();

    private IntPtr OnKeyboardHook(int code, IntPtr message, IntPtr dataPointer)
    {
        if (code >= 0 && _hook != IntPtr.Zero)
        {
            var messageValue = message.ToInt32();
            var isKeyDown = messageValue is WmKeyDown or WmSysKeyDown;
            var isKeyUp = messageValue is WmKeyUp or WmSysKeyUp;
            if (isKeyDown || isKeyUp)
            {
                var data = Marshal.PtrToStructure<NativeKeyboardHookData>(dataPointer);
                var key = (VirtualKey)unchecked((ushort)data.VirtualKey);
                if (_detector.Process(key, isKeyDown) is { } gesture)
                {
                    GestureCaptured?.Invoke(
                        this,
                        new HotKeyGestureEventArgs(gesture.Modifiers, gesture.Key));
                }
            }
        }

        return NativeMethods.CallNextHookEx(_hook, code, message, dataPointer);
    }
}
