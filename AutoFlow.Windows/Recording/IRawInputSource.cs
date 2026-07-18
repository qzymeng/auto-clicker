using AutoFlow.Core.Recording;

namespace AutoFlow.Windows.Recording;

internal interface IRawInputSource : IDisposable
{
    event EventHandler<RawInputEvent>? InputReceived;

    event EventHandler? StopShortcutPressed;

    void Start();

    void Stop();
}
