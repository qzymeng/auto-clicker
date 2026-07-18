using System.Runtime.InteropServices;

namespace AutoFlow.Windows.Native;

[StructLayout(LayoutKind.Sequential)]
internal struct NativeRect
{
    internal int Left;
    internal int Top;
    internal int Right;
    internal int Bottom;
}

[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
internal struct NativeMonitorInfo
{
    internal int Size;
    internal NativeRect MonitorBounds;
    internal NativeRect WorkBounds;
    internal uint Flags;

    [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
    internal string DeviceName;
}

internal enum NativeMonitorDpiType
{
    Effective = 0
}

[Flags]
internal enum NativeSetWindowPositionFlags : uint
{
    NoSize = 0x0001,
    NoMove = 0x0002,
    NoZOrder = 0x0004,
    NoActivate = 0x0010
}

internal delegate bool NativeMonitorEnumerationCallback(
    IntPtr monitorHandle,
    IntPtr deviceContext,
    ref NativeRect monitorBounds,
    IntPtr data);

internal delegate bool NativeWindowEnumerationCallback(IntPtr windowHandle, IntPtr data);
