using System.ComponentModel;
using System.Runtime.InteropServices;
using AutoFlow.Windows.Native;

namespace AutoFlow.Windows.Windows;

public sealed class NativeNoActivateWindowService
{
    private const int ExtendedStyleIndex = -20;
    private const int NoActivateStyle = 0x08000000;

    public void Apply(IntPtr windowHandle)
    {
        if (windowHandle == IntPtr.Zero)
        {
            throw new ArgumentException("窗口句柄无效。", nameof(windowHandle));
        }

        var style = NativeMethods.GetWindowLong(windowHandle, ExtendedStyleIndex);
        Marshal.SetLastPInvokeError(0);
        _ = NativeMethods.SetWindowLong(
            windowHandle,
            ExtendedStyleIndex,
            style | NoActivateStyle);
        var error = Marshal.GetLastWin32Error();
        if (error != 0)
        {
            throw new Win32Exception(error);
        }
    }
}
