using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using AutoFlow.Core.Displays;

namespace AutoFlow.App.Execution;

internal static class WpfPngScreenshotWriter
{
    public static void Save(CapturedScreenImage image, string path)
    {
        ArgumentNullException.ThrowIfNull(image);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        var directory = Path.GetDirectoryName(path)
            ?? throw new ArgumentException("截图路径必须包含目录。", nameof(path));
        Directory.CreateDirectory(directory);
        var bitmap = BitmapSource.Create(
            image.Width,
            image.Height,
            96,
            96,
            PixelFormats.Bgra32,
            null,
            image.Pixels,
            image.Stride);
        bitmap.Freeze();
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));

        using var stream = new FileStream(
            path,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.Read);
        encoder.Save(stream);
    }
}
