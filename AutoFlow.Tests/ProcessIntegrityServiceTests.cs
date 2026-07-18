using AutoFlow.Windows.Security;

namespace AutoFlow.Tests;

[TestClass]
public sealed class ProcessIntegrityServiceTests
{
    [TestMethod]
    public void GetCurrentProcessLevel_ReturnsKnownWindowsIntegrityLevel()
    {
        var service = new ProcessIntegrityService();

        Assert.AreNotEqual(ProcessIntegrityLevel.Unknown, service.GetCurrentProcessLevel());
    }

    [TestMethod]
    [DataRow(ProcessIntegrityLevel.Medium, ProcessIntegrityLevel.High, true)]
    [DataRow(ProcessIntegrityLevel.High, ProcessIntegrityLevel.High, false)]
    [DataRow(ProcessIntegrityLevel.High, ProcessIntegrityLevel.System, true)]
    [DataRow(ProcessIntegrityLevel.Unknown, ProcessIntegrityLevel.High, false)]
    [DataRow(ProcessIntegrityLevel.Medium, ProcessIntegrityLevel.Unknown, false)]
    public void IsHigherIntegrity_ComparesKnownLevelsOnly(
        ProcessIntegrityLevel current,
        ProcessIntegrityLevel target,
        bool expected)
    {
        Assert.AreEqual(expected, ProcessIntegrityService.IsHigherIntegrity(current, target));
    }
}
