using System.Runtime.InteropServices;

namespace AutoFlow.Windows.Native;

[StructLayout(LayoutKind.Sequential)]
internal struct NativeBitmapInfoHeader
{
    internal uint Size;
    internal int Width;
    internal int Height;
    internal ushort Planes;
    internal ushort BitCount;
    internal uint Compression;
    internal uint SizeImage;
    internal int XPixelsPerMeter;
    internal int YPixelsPerMeter;
    internal uint ColorsUsed;
    internal uint ColorsImportant;
}

[StructLayout(LayoutKind.Sequential)]
internal struct NativeBitmapInfo
{
    internal NativeBitmapInfoHeader Header;
    internal uint Color;
}
