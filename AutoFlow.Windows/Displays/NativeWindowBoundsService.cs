using System.ComponentModel;
using System.Runtime.InteropServices;
using AutoFlow.Core.Displays;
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
}
