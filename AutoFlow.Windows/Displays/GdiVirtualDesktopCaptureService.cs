using System.ComponentModel;
using System.Runtime.InteropServices;
using AutoFlow.Core.Displays;
using AutoFlow.Windows.Native;

namespace AutoFlow.Windows.Displays;

public sealed class GdiVirtualDesktopCaptureService : IVirtualDesktopCaptureService
{
    private const int SmXVirtualScreen = 76;
    private const int SmYVirtualScreen = 77;
    private const int SmCxVirtualScreen = 78;
    private const int SmCyVirtualScreen = 79;
    private const uint DibRgbColors = 0;
    private const uint Srccopy = 0x00CC0020;
    private const uint CaptureBlt = 0x40000000;

    public CapturedScreenImage Capture()
    {
        var left = NativeMethods.GetSystemMetrics(SmXVirtualScreen);
        var top = NativeMethods.GetSystemMetrics(SmYVirtualScreen);
        var width = NativeMethods.GetSystemMetrics(SmCxVirtualScreen);
        var height = NativeMethods.GetSystemMetrics(SmCyVirtualScreen);
        if (width <= 0 || height <= 0)
        {
            throw new InvalidOperationException("无法读取虚拟桌面尺寸。");
        }

        var screenDc = NativeMethods.GetDC(IntPtr.Zero);
        if (screenDc == IntPtr.Zero)
        {
            throw new Win32Exception(Marshal.GetLastPInvokeError(), "无法获取桌面设备上下文。");
        }

        IntPtr memoryDc = IntPtr.Zero;
        IntPtr bitmap = IntPtr.Zero;
        IntPtr oldBitmap = IntPtr.Zero;
        try
        {
            memoryDc = NativeMethods.CreateCompatibleDC(screenDc);
            if (memoryDc == IntPtr.Zero)
            {
                throw new Win32Exception(Marshal.GetLastPInvokeError(), "无法创建截图设备上下文。");
            }

            var stride = checked(width * 4);
            var bitmapInfo = new NativeBitmapInfo
            {
                Header = new NativeBitmapInfoHeader
                {
                    Size = (uint)Marshal.SizeOf<NativeBitmapInfoHeader>(),
                    Width = width,
                    Height = -height,
                    Planes = 1,
                    BitCount = 32,
                    Compression = 0,
                    SizeImage = (uint)checked(stride * height)
                }
            };
            bitmap = NativeMethods.CreateDIBSection(
                screenDc,
                ref bitmapInfo,
                DibRgbColors,
                out var bits,
                IntPtr.Zero,
                0);
            if (bitmap == IntPtr.Zero || bits == IntPtr.Zero)
            {
                throw new Win32Exception(Marshal.GetLastPInvokeError(), "无法创建截图位图。");
            }

            oldBitmap = NativeMethods.SelectObject(memoryDc, bitmap);
            if (oldBitmap == IntPtr.Zero)
            {
                throw new Win32Exception(Marshal.GetLastPInvokeError(), "无法选择截图位图。");
            }

            if (!NativeMethods.BitBlt(
                memoryDc,
                0,
                0,
                width,
                height,
                screenDc,
                left,
                top,
                Srccopy | CaptureBlt))
            {
                throw new Win32Exception(Marshal.GetLastPInvokeError(), "无法复制虚拟桌面图像。");
            }

            var pixels = new byte[checked(stride * height)];
            Marshal.Copy(bits, pixels, 0, pixels.Length);
            return new CapturedScreenImage(left, top, width, height, stride, pixels);
        }
        finally
        {
            if (oldBitmap != IntPtr.Zero && memoryDc != IntPtr.Zero)
            {
                NativeMethods.SelectObject(memoryDc, oldBitmap);
            }

            if (bitmap != IntPtr.Zero)
            {
                NativeMethods.DeleteObject(bitmap);
            }

            if (memoryDc != IntPtr.Zero)
            {
                NativeMethods.DeleteDC(memoryDc);
            }

            NativeMethods.ReleaseDC(IntPtr.Zero, screenDc);
        }
    }
}
