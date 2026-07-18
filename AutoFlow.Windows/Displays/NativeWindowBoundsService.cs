using System.ComponentModel;
using System.Runtime.InteropServices;
using AutoFlow.Core.Displays;
using AutoFlow.Core.Windows;
using AutoFlow.Windows.Native;

namespace AutoFlow.Windows.Displays;

public sealed class NativeWindowBoundsService
{
    public void SetBounds(IntPtr windowHandle, DisplayMonitorSnapshot monitor)
    {
        ArgumentNullException.ThrowIfNull(monitor);

        if (windowHandle == IntPtr.Zero)
        {
            throw new ArgumentException("窗口句柄无效。", nameof(windowHandle));
        }

        if (!NativeMethods.SetWindowPos(
                windowHandle,
                IntPtr.Zero,
                monitor.Left,
                monitor.Top,
                monitor.Width,
                monitor.Height,
                NativeSetWindowPositionFlags.NoZOrder |
                NativeSetWindowPositionFlags.NoActivate))
        {
            throw new Win32Exception(Marshal.GetLastWin32Error());
        }
    }

    public void SetBounds(IntPtr windowHandle, int left, int top, int width, int height)
    {
        if (windowHandle == IntPtr.Zero)
        {
            throw new ArgumentException("窗口句柄无效。", nameof(windowHandle));
        }

        if (!NativeMethods.SetWindowPos(
                windowHandle,
                IntPtr.Zero,
                left,
                top,
                width,
                height,
                NativeSetWindowPositionFlags.NoZOrder |
                NativeSetWindowPositionFlags.NoActivate))
        {
            throw new Win32Exception(Marshal.GetLastWin32Error());
        }
    }

    public WindowClientBounds GetBounds(IntPtr windowHandle)
    {
        if (windowHandle == IntPtr.Zero ||
            !NativeMethods.GetWindowRect(windowHandle, out var rectangle))
        {
            throw new Win32Exception(Marshal.GetLastWin32Error());
        }

        return new WindowClientBounds(
            rectangle.Left,
            rectangle.Top,
            rectangle.Right - rectangle.Left,
            rectangle.Bottom - rectangle.Top);
    }
}
