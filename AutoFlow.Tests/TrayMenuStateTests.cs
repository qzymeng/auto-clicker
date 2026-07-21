using AutoFlow.App.Tray;
using AutoFlow.Core.Execution;

namespace AutoFlow.Tests;

[TestClass]
public sealed class TrayMenuStateTests
{
    [TestMethod]
    [DataRow(ExecutionState.Idle, false, false, false)]
    [DataRow(ExecutionState.Running, true, false, true)]
    [DataRow(ExecutionState.WaitingForTarget, true, false, true)]
    [DataRow(ExecutionState.Paused, false, true, true)]
    [DataRow(ExecutionState.Stopping, false, false, false)]
    public void FromExecutionState_MapsCommandAvailability(
        ExecutionState state,
        bool canPause,
        bool canResume,
        bool canStop)
    {
        var menuState = TrayMenuState.FromExecutionState(state);

        Assert.AreEqual(canPause, menuState.CanPause);
        Assert.AreEqual(canResume, menuState.CanResume);
        Assert.AreEqual(canStop, menuState.CanStop);
    }
}
