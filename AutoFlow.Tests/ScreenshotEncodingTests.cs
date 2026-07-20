using AutoFlow.App.Execution;
using AutoFlow.Core.Displays;

namespace AutoFlow.Tests;

[TestClass]
public sealed class ScreenshotEncodingTests
{
    [TestMethod]
    public void Save_WithBgraPixels_WritesPngFile()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"autoflow-png-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, "failure.png");

        try
        {
            var image = new CapturedScreenImage(
                -10,
                0,
                2,
                1,
                8,
                [0, 0, 255, 255, 0, 255, 0, 255]);

            WpfPngScreenshotWriter.Save(image, path);

            var bytes = File.ReadAllBytes(path);
            CollectionAssert.AreEqual(
                new byte[] { 0x89, 0x50, 0x4E, 0x47 },
                bytes.Take(4).ToArray());
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [TestMethod]
    public void Constructor_WithInsufficientPixels_Throws()
    {
        Assert.ThrowsExactly<ArgumentException>(() =>
            new CapturedScreenImage(0, 0, 2, 2, 8, [0, 1, 2]));
    }
}
