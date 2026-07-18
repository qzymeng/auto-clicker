using System.ComponentModel;
using System.Runtime.InteropServices;
using AutoFlow.Core.Displays;
using AutoFlow.Windows.Native;

namespace AutoFlow.Windows.Displays;

public sealed class DisplayMonitorService : IDisplayMonitorService
{
    private const uint PrimaryMonitorFlag = 0x00000001;

    public IReadOnlyList<DisplayMonitorSnapshot> GetMonitors()
    {
        var monitors = new List<(bool IsPrimary, DisplayMonitorSnapshot Snapshot)>();
        NativeMonitorEnumerationCallback callback = (
            IntPtr monitorHandle,
            IntPtr deviceContext,
            ref NativeRect monitorBounds,
            IntPtr data) =>
        {
            var info = new NativeMonitorInfo
            {
                Size = Marshal.SizeOf<NativeMonitorInfo>(),
                DeviceName = string.Empty
            };

            if (!NativeMethods.GetMonitorInfo(monitorHandle, ref info))
            {
                throw new Win32Exception(Marshal.GetLastWin32Error());
            }

            var dpi = GetMonitorDpi(monitorHandle);
            var bounds = info.MonitorBounds;
            monitors.Add((
                (info.Flags & PrimaryMonitorFlag) != 0,
                new DisplayMonitorSnapshot(
                    info.DeviceName,
                    bounds.Left,
                    bounds.Top,
                    bounds.Right - bounds.Left,
                    bounds.Bottom - bounds.Top,
                    dpi.DpiX,
                    dpi.DpiY)));
            return true;
        };

        if (!NativeMethods.EnumDisplayMonitors(
                IntPtr.Zero,
                IntPtr.Zero,
                callback,
                IntPtr.Zero))
        {
            throw new Win32Exception(Marshal.GetLastWin32Error());
        }

        return monitors
            .OrderByDescending(item => item.IsPrimary)
            .ThenBy(item => item.Snapshot.Top)
            .ThenBy(item => item.Snapshot.Left)
            .Select(item => item.Snapshot)
            .ToArray();
    }

    private static (uint DpiX, uint DpiY) GetMonitorDpi(IntPtr monitorHandle)
    {
        try
        {
            var result = NativeMethods.GetDpiForMonitor(
                monitorHandle,
                NativeMonitorDpiType.Effective,
                out var dpiX,
                out var dpiY);

            return result == 0 && dpiX > 0 && dpiY > 0
                ? (dpiX, dpiY)
                : (96, 96);
        }
        catch (DllNotFoundException)
        {
            return (96, 96);
        }
        catch (EntryPointNotFoundException)
        {
            return (96, 96);
        }
    }
}
