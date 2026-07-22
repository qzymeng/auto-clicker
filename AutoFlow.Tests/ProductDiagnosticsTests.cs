using AutoFlow.Core.Product;

namespace AutoFlow.Tests;

[TestClass]
public sealed class ProductDiagnosticsTests
{
    [TestMethod]
    public void ToClipboardText_ContainsEnvironmentButNeverUserAutomationContent()
    {
        var diagnostics = new ProductDiagnostics(
            "1.0.0",
            "1.0.0.0",
            ".NET 10.0.0",
            "Microsoft Windows 11",
            "X64",
            "便携模式",
            @"E:\AutoFlow",
            @"E:\AutoFlow\Logs");

        var text = diagnostics.ToClipboardText();

        StringAssert.Contains(text, "AutoFlow 1.0.0");
        StringAssert.Contains(text, "X64");
        StringAssert.Contains(text, @"E:\AutoFlow\Logs");
        Assert.IsFalse(text.Contains("actions", StringComparison.OrdinalIgnoreCase));
        Assert.IsFalse(text.Contains("coordinates", StringComparison.OrdinalIgnoreCase));
        Assert.IsFalse(text.Contains("keystrokes", StringComparison.OrdinalIgnoreCase));
    }
}
