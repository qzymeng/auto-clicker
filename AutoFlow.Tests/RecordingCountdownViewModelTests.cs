using AutoFlow.App.Recording;

namespace AutoFlow.Tests;

[TestClass]
public sealed class RecordingCountdownViewModelTests
{
    [TestMethod]
    public void Advance_ReachesCompletedStateAtZero()
    {
        var viewModel = new RecordingCountdownViewModel(2, "准备录制", "请切换窗口", "取消");

        Assert.IsFalse(viewModel.Advance());
        Assert.AreEqual(1, viewModel.RemainingSeconds);
        Assert.IsTrue(viewModel.Advance());
        Assert.AreEqual(0, viewModel.RemainingSeconds);
        Assert.IsTrue(viewModel.IsCompleted);
    }

    [TestMethod]
    public void Cancel_PreventsCountdownCompletion()
    {
        var viewModel = new RecordingCountdownViewModel(3, "准备录制", "请切换窗口", "取消");

        viewModel.Cancel();

        Assert.IsTrue(viewModel.IsCancelled);
        Assert.IsFalse(viewModel.Advance());
        Assert.AreEqual(3, viewModel.RemainingSeconds);
    }
}
