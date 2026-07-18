using AutoFlow.App.Security;

namespace AutoFlow.Tests;

[TestClass]
public sealed class ElevationServiceTests
{
    [TestMethod]
    public void CreateStartInfo_UsesRunAsAndPreservesArguments()
    {
        var startInfo = ElevationService.CreateStartInfo(
            @"C:\AutoFlow\AutoFlow.App.exe",
            ["--recording-test", "value with spaces"]);

        Assert.AreEqual(@"C:\AutoFlow\AutoFlow.App.exe", startInfo.FileName);
        Assert.AreEqual("runas", startInfo.Verb);
        Assert.IsTrue(startInfo.UseShellExecute);
        CollectionAssert.AreEqual(
            new[] { "--recording-test", "value with spaces" },
            startInfo.ArgumentList.ToArray());
    }
}
