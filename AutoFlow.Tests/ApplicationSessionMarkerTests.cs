using AutoFlow.Storage.Recovery;

namespace AutoFlow.Tests;

[TestClass]
public sealed class ApplicationSessionMarkerTests
{
    [TestMethod]
    public void Start_AfterAbnormalTermination_ReportsPreviousSessionOncePerInstance()
    {
        var directory = CreateDirectory();
        try
        {
            var path = Path.Combine(directory, ".session.json");
            var first = new ApplicationSessionMarker(path);
            Assert.IsFalse(first.Start().PreviousSessionCrashed);

            var restarted = new ApplicationSessionMarker(path);
            var result = restarted.Start();

            Assert.IsTrue(result.PreviousSessionCrashed);
            Assert.IsNotNull(result.PreviousSessionStartedAtUtc);
            Assert.AreEqual(result, restarted.Start());
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    public void Complete_AfterNormalExit_RemovesMarker()
    {
        var directory = CreateDirectory();
        try
        {
            var path = Path.Combine(directory, ".session.json");
            var marker = new ApplicationSessionMarker(path);
            marker.Start();

            marker.Complete();

            Assert.IsFalse(File.Exists(path));
            Assert.IsFalse(new ApplicationSessionMarker(path).Start().PreviousSessionCrashed);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    private static string CreateDirectory()
    {
        var path = Path.Combine(Path.GetTempPath(), $"autoflow-session-{Guid.NewGuid():N}");
        Directory.CreateDirectory(path);
        return path;
    }
}
