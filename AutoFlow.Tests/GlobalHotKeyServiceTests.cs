using AutoFlow.Core.HotKeys;
using AutoFlow.Windows.HotKeys;
using AutoFlow.App.HotKeys;

namespace AutoFlow.Tests;

[TestClass]
public sealed class GlobalHotKeyServiceTests
{
    [TestMethod]
    public void Apply_WhenAllAvailable_RegistersEnabledBindingsAndRoutesMessages()
    {
        var native = new FakeHotKeyNativeApi();
        using var service = new GlobalHotKeyService(native);

        service.Apply(new IntPtr(42), HotKeyDefaults.Create());

        Assert.HasCount(7, native.RegisterCalls);
        Assert.IsTrue(service.TryGetCommand(
            GlobalHotKeyService.WmHotKey,
            new IntPtr(0x4200 + (int)HotKeyCommand.StopTask),
            out var command));
        Assert.AreEqual(HotKeyCommand.StopTask, command);
        Assert.IsTrue(native.RegisterCalls.All(call => (call.Modifiers & 0x4000) != 0));
    }

    [TestMethod]
    public void Apply_WhenCandidatePartiallyFails_RestoresPreviousBindings()
    {
        var native = new FakeHotKeyNativeApi();
        using var service = new GlobalHotKeyService(native);
        var original = HotKeyDefaults.Create();
        service.Apply(new IntPtr(42), original);
        native.FailNextRegistrationAt = native.RegisterCalls.Count + 2;
        var candidate = HotKeyDefaults.Create();
        candidate[0].Key = AutoFlow.Core.Input.VirtualKey.F7;

        Assert.Throws<System.ComponentModel.Win32Exception>(
            () => service.Apply(new IntPtr(42), candidate));

        Assert.AreEqual(original[0].Key, service.RegisteredBindings[0].Key);
        Assert.IsGreaterThanOrEqualTo(8, native.UnregisterCalls.Count);
    }

    [TestMethod]
    public void Dispose_IsIdempotent()
    {
        var native = new FakeHotKeyNativeApi();
        var service = new GlobalHotKeyService(native);
        service.Apply(new IntPtr(42), HotKeyDefaults.Create());

        service.Dispose();
        var count = native.UnregisterCalls.Count;
        service.Dispose();

        Assert.HasCount(count, native.UnregisterCalls);
    }

    [TestMethod]
    public void ProcessMessage_WhileCaptureIsActive_ConsumesWithoutDispatching()
    {
        var native = new FakeHotKeyNativeApi();
        using var service = new GlobalHotKeyService(native);
        using var controller = new HotKeyRegistrationController(service);
        var dispatchCount = 0;
        controller.CommandPressed += (_, _) => dispatchCount++;
        controller.Initialize(new IntPtr(42), HotKeyDefaults.Create());
        var parameter = new IntPtr(0x4200 + (int)HotKeyCommand.StartTask);

        controller.SetCaptureActive(true);
        Assert.IsTrue(controller.ProcessMessage(GlobalHotKeyService.WmHotKey, parameter));
        Assert.AreEqual(0, dispatchCount);

        controller.SetCaptureActive(false);
        Assert.IsTrue(controller.ProcessMessage(GlobalHotKeyService.WmHotKey, parameter));
        Assert.AreEqual(1, dispatchCount);
    }

    private sealed class FakeHotKeyNativeApi : IHotKeyNativeApi
    {
        public List<(int Id, uint Modifiers, uint Key)> RegisterCalls { get; } = [];
        public List<int> UnregisterCalls { get; } = [];
        public int? FailNextRegistrationAt { get; set; }

        public bool RegisterHotKey(IntPtr windowHandle, int id, uint modifiers, uint virtualKey)
        {
            RegisterCalls.Add((id, modifiers, virtualKey));
            return RegisterCalls.Count != FailNextRegistrationAt;
        }

        public bool UnregisterHotKey(IntPtr windowHandle, int id)
        {
            UnregisterCalls.Add(id);
            return true;
        }
    }
}
