using System.ComponentModel;
using AutoFlow.Windows.Native;

namespace AutoFlow.Windows.Recording;

internal interface IGlobalHotKeyNativeApi
{
    bool RegisterHotKey(IntPtr windowHandle, int id, uint modifiers, uint virtualKey);

    bool UnregisterHotKey(IntPtr windowHandle, int id);
}

internal sealed class GlobalHotKeyNativeApi : IGlobalHotKeyNativeApi
{
    public bool RegisterHotKey(IntPtr windowHandle, int id, uint modifiers, uint virtualKey) =>
        NativeMethods.RegisterHotKey(windowHandle, id, modifiers, virtualKey);

    public bool UnregisterHotKey(IntPtr windowHandle, int id) =>
        NativeMethods.UnregisterHotKey(windowHandle, id);
}

public sealed class GlobalHotKeyRegistration : IDisposable
{
    private const int WmHotKey = 0x0312;
    private const uint ModAlt = 0x0001;
    private const uint ModControl = 0x0002;
    private const uint ModNoRepeat = 0x4000;
    private const uint F12 = 0x7B;
    private readonly IGlobalHotKeyNativeApi _nativeApi;
    private IntPtr _windowHandle;
    private bool _disposed;

    public const int StopHotKeyId = 0x4155;

    public GlobalHotKeyRegistration()
        : this(new GlobalHotKeyNativeApi())
    {
    }

    internal GlobalHotKeyRegistration(IGlobalHotKeyNativeApi nativeApi)
    {
        _nativeApi = nativeApi ?? throw new ArgumentNullException(nameof(nativeApi));
    }

    public bool IsRegistered { get; private set; }

    public void Register(IntPtr windowHandle)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (windowHandle == IntPtr.Zero)
        {
            throw new ArgumentException("A valid window handle is required.", nameof(windowHandle));
        }

        if (IsRegistered)
        {
            throw new InvalidOperationException("The stop hotkey is already registered.");
        }

        if (!_nativeApi.RegisterHotKey(
                windowHandle,
                StopHotKeyId,
                ModControl | ModAlt | ModNoRepeat,
                F12))
        {
            throw new Win32Exception("Ctrl+Alt+F12 could not be registered.");
        }

        _windowHandle = windowHandle;
        IsRegistered = true;
    }

    public bool IsStopMessage(int message, IntPtr parameter) =>
        IsRegistered && message == WmHotKey && parameter.ToInt32() == StopHotKeyId;

    public void Unregister()
    {
        if (!IsRegistered)
        {
            return;
        }

        _nativeApi.UnregisterHotKey(_windowHandle, StopHotKeyId);
        IsRegistered = false;
        _windowHandle = IntPtr.Zero;
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        Unregister();
        _disposed = true;
    }
}
