using AutoFlow.App;
using AutoFlow.Core.Configuration;

namespace AutoFlow.Tests;

[TestClass]
public sealed class WindowClosePolicyTests
{
    [TestMethod]
    public void Decide_MinimizeToTrayWithoutExplicitExit_ReturnsHide()
    {
        Assert.AreEqual(
            WindowCloseAction.HideToTray,
            WindowClosePolicy.Decide(CloseBehavior.MinimizeToTray, explicitExit: false));
    }

    [TestMethod]
    [DataRow(CloseBehavior.Exit, false)]
    [DataRow(CloseBehavior.Exit, true)]
    [DataRow(CloseBehavior.MinimizeToTray, true)]
    public void Decide_ExitBehaviorOrExplicitExit_ReturnsClose(
        CloseBehavior closeBehavior,
        bool explicitExit)
    {
        Assert.AreEqual(
            WindowCloseAction.Close,
            WindowClosePolicy.Decide(closeBehavior, explicitExit));
    }
}
