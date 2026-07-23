using AutoFlow.Windows.Scheduling;

namespace AutoFlow.Tests;

[TestClass]
public sealed class CurrentUserStartupServiceTests
{
    [TestMethod]
    public void Register_WritesCurrentExecutableWithAutoStartArgument()
    {
        var registry = new FakeStartupRegistry();
        var service = new CurrentUserStartupService(@"C:\Apps\AutoFlow.App.exe", false, registry);

        service.Register();

        Assert.AreEqual(
            "\"C:\\Apps\\AutoFlow.App.exe\" --autostart",
            registry.Value);
        Assert.IsTrue(service.IsRegistered());
    }

    [TestMethod]
    public void IsRegistered_WhenValuePointsToAnotherLocation_ReturnsFalse()
    {
        var registry = new FakeStartupRegistry
        {
            Value = "\"C:\\Old\\AutoFlow.App.exe\" --autostart"
        };
        var service = new CurrentUserStartupService(@"C:\Apps\AutoFlow.App.exe", false, registry);

        Assert.IsFalse(service.IsRegistered());
    }

    [TestMethod]
    public void Unregister_RemovesStartupValueAndIsIdempotent()
    {
        var registry = new FakeStartupRegistry { Value = "existing" };
        var service = new CurrentUserStartupService(@"C:\Apps\AutoFlow.App.exe", false, registry);

        service.Unregister();
        service.Unregister();

        Assert.IsNull(registry.Value);
    }

    private sealed class FakeStartupRegistry : IStartupRegistry
    {
        public string? Value { get; set; }

        public string? GetValue(string keyPath, string valueName)
        {
            Assert.AreEqual(CurrentUserStartupService.RunKeyPath, keyPath);
            Assert.AreEqual(CurrentUserStartupService.ValueName, valueName);
            return Value;
        }

        public void SetValue(string keyPath, string valueName, string value)
        {
            Assert.AreEqual(CurrentUserStartupService.RunKeyPath, keyPath);
            Assert.AreEqual(CurrentUserStartupService.ValueName, valueName);
            Value = value;
        }

        public void DeleteValue(string keyPath, string valueName)
        {
            Assert.AreEqual(CurrentUserStartupService.RunKeyPath, keyPath);
            Assert.AreEqual(CurrentUserStartupService.ValueName, valueName);
            Value = null;
        }
    }
}
