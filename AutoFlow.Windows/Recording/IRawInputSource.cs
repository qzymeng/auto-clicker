using AutoFlow.Core.Recording;

namespace AutoFlow.Windows.Recording;

internal interface IRawInputSource : IDisposable
{
    event EventHandler<RawInputEvent>? InputReceived;

    event EventHandler? StopShortcutPressed;

    IntPtr IgnoredWindowHandle { get; set; }

    void Start();

    void Stop();
}
