using AutoFlow.Core.Automation.Models;
using AutoFlow.Core.Execution;

namespace AutoFlow.Tests;

[TestClass]
public sealed class ActionExecutorRegistryTests
{
    [TestMethod]
    public void Constructor_WithDuplicateActionType_Throws()
    {
        Assert.ThrowsExactly<ArgumentException>(
            () => new ActionExecutorRegistry(
                [new DelegateActionExecutor(), new DelegateActionExecutor()]));
    }

    [TestMethod]
    public void GetExecutor_WhenActionTypeIsNotRegistered_Throws()
    {
        var registry = new ActionExecutorRegistry([new DelegateActionExecutor()]);

        Assert.ThrowsExactly<InvalidOperationException>(
            () => registry.GetExecutor(ActionType.TextInput));
    }
}
