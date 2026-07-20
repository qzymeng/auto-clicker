namespace AutoFlow.Core.Displays;

public sealed class CapturedScreenImage
{
    public CapturedScreenImage(
        int left,
        int top,
        int width,
        int height,
        int stride,
        byte[] pixels)
    {
        if (width <= 0 || height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(width), "截图尺寸必须大于零。");
        }

        if (stride < checked(width * 4))
        {
            throw new ArgumentOutOfRangeException(nameof(stride), "截图步幅不足以容纳 BGRA 像素。");
        }

        ArgumentNullException.ThrowIfNull(pixels);
        if (pixels.Length < checked(stride * height))
        {
            throw new ArgumentException("截图像素数据长度不足。", nameof(pixels));
        }

        Left = left;
        Top = top;
        Width = width;
        Height = height;
        Stride = stride;
        Pixels = pixels;
    }

    public int Left { get; }

    public int Top { get; }

    public int Width { get; }

    public int Height { get; }

    public int Stride { get; }

    public byte[] Pixels { get; }
}

public interface IVirtualDesktopCaptureService
{
    CapturedScreenImage Capture();
}
