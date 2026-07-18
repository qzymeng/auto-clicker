using AutoFlow.Windows.Recording;

namespace AutoFlow.Tests;

[TestClass]
public sealed class GlobalHotKeyRegistrationTests
{
    [TestMethod]
    public void Register_UsesControlAltF12WithoutRepeat()
    {
        var nativeApi = new FakeGlobalHotKeyNativeApi();
        using var registration = new GlobalHotKeyRegistration(nativeApi);
        var windowHandle = new IntPtr(42);

        registration.Register(windowHandle);

        Assert.AreEqual(windowHandle, nativeApi.RegisteredWindowHandle);
        Assert.AreEqual(GlobalHotKeyRegistration.StopHotKeyId, nativeApi.RegisteredId);
        Assert.AreEqual(0x4003u, nativeApi.RegisteredModifiers);
        Assert.AreEqual(0x7Bu, nativeApi.RegisteredVirtualKey);
        Assert.IsTrue(registration.IsRegistered);
        Assert.IsTrue(registration.IsStopMessage(0x0312, new IntPtr(GlobalHotKeyRegistration.StopHotKeyId)));
    }

    [TestMethod]
    public void Register_WhenAlreadyRegistered_Throws()
    {
        using var registration = new GlobalHotKeyRegistration(new FakeGlobalHotKeyNativeApi());
        registration.Register(new IntPtr(42));

        Assert.Throws<InvalidOperationException>(() => registration.Register(new IntPtr(42)));
    }

    [TestMethod]
    public void Register_WhenHotKeyIsUnavailable_Throws()
    {
        var nativeApi = new FakeGlobalHotKeyNativeApi { RegisterResult = false };
        using var registration = new GlobalHotKeyRegistration(nativeApi);

        Assert.Throws<System.ComponentModel.Win32Exception>(() => registration.Register(new IntPtr(42)));
        Assert.IsFalse(registration.IsRegistered);
    }

    [TestMethod]
    public void Dispose_UnregistersOnlyOnce()
    {
        var nativeApi = new FakeGlobalHotKeyNativeApi();
        var registration = new GlobalHotKeyRegistration(nativeApi);
        registration.Register(new IntPtr(42));

        registration.Dispose();
        registration.Dispose();

        Assert.AreEqual(1, nativeApi.UnregisterCount);
    }

    private sealed class FakeGlobalHotKeyNativeApi : IGlobalHotKeyNativeApi
    {
        public bool RegisterResult { get; init; } = true;

        public IntPtr RegisteredWindowHandle { get; private set; }

        public int RegisteredId { get; private set; }

        public uint RegisteredModifiers { get; private set; }

        public uint RegisteredVirtualKey { get; private set; }

        public int UnregisterCount { get; private set; }

        public bool RegisterHotKey(IntPtr windowHandle, int id, uint modifiers, uint virtualKey)
        {
            RegisteredWindowHandle = windowHandle;
            RegisteredId = id;
            RegisteredModifiers = modifiers;
            RegisteredVirtualKey = virtualKey;
            return RegisterResult;
        }

        public bool UnregisterHotKey(IntPtr windowHandle, int id)
        {
            UnregisterCount++;
            return true;
        }
    }
}
