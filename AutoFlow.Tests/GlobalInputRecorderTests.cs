using AutoFlow.Core.Input;
using AutoFlow.Core.Recording;
using AutoFlow.Windows.Recording;

namespace AutoFlow.Tests;

[TestClass]
public sealed class GlobalInputRecorderTests
{
    [TestMethod]
    public async Task StartAndStop_CapturesEventsAndCleansSourceOnce()
    {
        var source = new FakeRawInputSource();
        await using var recorder = new GlobalInputRecorder(source);

        recorder.Start();
        source.Emit(RawInputEvent.KeyDown(0, VirtualKey.A));
        source.Emit(RawInputEvent.KeyUp(25, VirtualKey.A));
        Assert.AreEqual(2, recorder.CapturedEventCount);
        var first = await recorder.StopAsync();
        var second = await recorder.StopAsync();

        Assert.HasCount(2, first.Events);
        Assert.AreSame(first, second);
        Assert.AreEqual(1, source.StartCount);
        Assert.AreEqual(1, source.StopCount);
        Assert.IsFalse(recorder.IsRecording);
    }

    [TestMethod]
    public async Task Start_WhenAlreadyRecording_RejectsSecondSession()
    {
        var source = new FakeRawInputSource();
        await using var recorder = new GlobalInputRecorder(source);
        recorder.Start();

        Assert.Throws<InvalidOperationException>(recorder.Start);
    }

    [TestMethod]
    public async Task IgnoredWindowHandle_IsForwardedAndLockedDuringRecording()
    {
        var source = new FakeRawInputSource();
        await using var recorder = new GlobalInputRecorder(source);

        recorder.IgnoredWindowHandle = new IntPtr(88);
        recorder.Start();

        Assert.AreEqual(new IntPtr(88), source.IgnoredWindowHandle);
        Assert.Throws<InvalidOperationException>(
            () => recorder.IgnoredWindowHandle = new IntPtr(99));
    }

    [TestMethod]
    public async Task StopShortcutFromSource_IsForwardedWithoutBlockingCapture()
    {
        var source = new FakeRawInputSource();
        await using var recorder = new GlobalInputRecorder(source);
        var raised = 0;
        recorder.StopShortcutPressed += (_, _) => raised++;
        recorder.Start();

        source.EmitStopShortcut();
        source.Emit(RawInputEvent.KeyDown(10, VirtualKey.B));
        var result = await recorder.StopAsync();

        Assert.AreEqual(1, raised);
        Assert.HasCount(1, result.Events);
    }

    private sealed class FakeRawInputSource : IRawInputSource
    {
        public event EventHandler<RawInputEvent>? InputReceived;

        public event EventHandler? StopShortcutPressed;

        public IntPtr IgnoredWindowHandle { get; set; }

        public int StartCount { get; private set; }

        public int StopCount { get; private set; }

        public void Start()
        {
            StartCount++;
        }

        public void Stop()
        {
            StopCount++;
        }

        public void Dispose()
        {
        }

        public void Emit(RawInputEvent input)
        {
            InputReceived?.Invoke(this, input);
        }

        public void EmitStopShortcut()
        {
            StopShortcutPressed?.Invoke(this, EventArgs.Empty);
        }
    }
}
