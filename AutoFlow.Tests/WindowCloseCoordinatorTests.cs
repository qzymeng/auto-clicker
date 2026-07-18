using AutoFlow.App;

namespace AutoFlow.Tests;

[TestClass]
public sealed class WindowCloseCoordinatorTests
{
    [TestMethod]
    public async Task RequestCloseAsync_WhenLeaveCheckCompletesSynchronously_DefersCloseAction()
    {
        var scheduledActions = new List<Action>();
        var coordinator = new WindowCloseCoordinator(scheduledActions.Add);
        var closeCount = 0;

        await coordinator.RequestCloseAsync(
            () => Task.FromResult(true),
            () => closeCount++);

        Assert.AreEqual(0, closeCount);
        Assert.IsTrue(coordinator.CanCloseImmediately);
        Assert.HasCount(1, scheduledActions);

        scheduledActions[0]();

        Assert.AreEqual(1, closeCount);
    }
}
