using AutoFlow.Core.HotKeys;
using AutoFlow.Core.Input;

namespace AutoFlow.Tests;

[TestClass]
public sealed class HotKeyBindingValidatorTests
{
    private readonly HotKeyBindingValidator _validator = new();

    [TestMethod]
    public void Validate_DefaultBindings_AreValidAndComplete()
    {
        var bindings = HotKeyDefaults.Create();

        var result = _validator.Validate(bindings);

        Assert.IsTrue(result.IsValid);
        CollectionAssert.AreEquivalent(
            Enum.GetValues<HotKeyCommand>(),
            bindings.Select(binding => binding.Command).ToArray());
    }

    [TestMethod]
    public void Validate_EnabledBindingWithoutModifier_ReturnsIssue()
    {
        var bindings = HotKeyDefaults.Create();
        bindings[0].Modifiers = HotKeyModifiers.None;

        var result = _validator.Validate(bindings);

        Assert.IsFalse(result.IsValid);
        Assert.IsTrue(result.Issues.Any(issue => issue.Command == HotKeyCommand.StartTask));
    }

    [TestMethod]
    public void Validate_DuplicateCombination_ReturnsIssuesForBothCommands()
    {
        var bindings = HotKeyDefaults.Create();
        bindings[1].Modifiers = bindings[0].Modifiers;
        bindings[1].Key = bindings[0].Key;

        var result = _validator.Validate(bindings);

        Assert.IsFalse(result.IsValid);
        Assert.AreEqual(2, result.Issues.Count(issue => issue.Message.Contains("重复")));
    }

    [TestMethod]
    public void Validate_ClearedBinding_IsAllowed()
    {
        var bindings = HotKeyDefaults.Create();
        bindings[0].Modifiers = HotKeyModifiers.None;
        bindings[0].Key = null;

        Assert.IsTrue(_validator.Validate(bindings).IsValid);
    }
}
