using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using AutoFlow.Core.Windows;
using AutoFlow.Windows.Native;

namespace AutoFlow.Windows.Windows;

public sealed class WindowCatalogService : IWindowCatalogService
{
    private const uint GetRootAncestor = 2;

    public IReadOnlyList<WindowSnapshot> GetVisibleWindows()
    {
        return EnumerateVisibleWindows()
            .OrderBy(window => window.ProcessName, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(window => window.Title, StringComparer.CurrentCultureIgnoreCase)
            .ToArray();
    }

    public WindowSnapshot? GetWindowAtScreenPoint(int screenX, int screenY)
    {
        return WindowHitTester.FindTopmostAtPoint(
            EnumerateVisibleWindows(),
            screenX,
            screenY);
    }

    private static IReadOnlyList<WindowSnapshot> EnumerateVisibleWindows()
    {
        var windows = new List<WindowSnapshot>();
        NativeWindowEnumerationCallback callback = (windowHandle, _) =>
        {
            var snapshot = CreateSnapshot(windowHandle, requireVisibleAndTitled: true);
            if (snapshot is not null)
            {
                windows.Add(snapshot);
            }

            return true;
        };

        if (!NativeMethods.EnumWindows(callback, IntPtr.Zero))
        {
            throw new Win32Exception(Marshal.GetLastWin32Error());
        }

        return windows;
    }

    private static WindowSnapshot? CreateSnapshot(
        IntPtr windowHandle,
        bool requireVisibleAndTitled)
    {
        if (windowHandle == IntPtr.Zero ||
            (requireVisibleAndTitled && !NativeMethods.IsWindowVisible(windowHandle)))
        {
            return null;
        }

        var title = GetWindowText(windowHandle);
        if (requireVisibleAndTitled && string.IsNullOrWhiteSpace(title))
        {
            return null;
        }

        NativeMethods.GetWindowThreadProcessId(windowHandle, out var processId);
        if (processId == 0 || processId == Environment.ProcessId)
        {
            return null;
        }

        if (!TryGetClientBounds(windowHandle, out var clientBounds))
        {
            return null;
        }

        var className = new StringBuilder(256);
        _ = NativeMethods.GetClassName(windowHandle, className, className.Capacity);

        string processName = string.Empty;
        string? executablePath = null;
        try
        {
            using var process = Process.GetProcessById(checked((int)processId));
            processName = process.ProcessName;
            try
            {
                executablePath = process.MainModule?.FileName;
            }
            catch (Exception exception) when (
                exception is Win32Exception or InvalidOperationException or NotSupportedException)
            {
                // Higher-integrity processes may deny executable-path access.
            }
        }
        catch (ArgumentException)
        {
            return null;
        }

        NativeMethods.GetWindowRect(windowHandle, out var outerRectangle);
        return new WindowSnapshot(
            windowHandle,
            title,
            className.ToString(),
            processName,
            executablePath,
            clientBounds)
        {
            ProcessId = checked((int)processId),
            OuterBounds = new WindowClientBounds(
                outerRectangle.Left,
                outerRectangle.Top,
                outerRectangle.Right - outerRectangle.Left,
                outerRectangle.Bottom - outerRectangle.Top)
        };
    }

    private static bool TryGetClientBounds(
        IntPtr windowHandle,
        out WindowClientBounds bounds)
    {
        bounds = new WindowClientBounds(0, 0, 0, 0);
        if (!NativeMethods.GetClientRect(windowHandle, out var rectangle))
        {
            return false;
        }

        var origin = new NativePoint();
        if (!NativeMethods.ClientToScreen(windowHandle, ref origin))
        {
            return false;
        }

        bounds = new WindowClientBounds(
            origin.X,
            origin.Y,
            rectangle.Right - rectangle.Left,
            rectangle.Bottom - rectangle.Top);
        return bounds.Width > 0 && bounds.Height > 0;
    }

    private static string GetWindowText(IntPtr windowHandle)
    {
        var length = NativeMethods.GetWindowTextLength(windowHandle);
        if (length <= 0)
        {
            return string.Empty;
        }

        var text = new StringBuilder(length + 1);
        _ = NativeMethods.GetWindowText(windowHandle, text, text.Capacity);
        return text.ToString();
    }
}
