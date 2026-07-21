using AutoFlow.Core.HotKeys;

namespace AutoFlow.App.HotKeys;

public interface IHotKeyRegistrationController : IDisposable
{
    IReadOnlyList<HotKeyBinding> CurrentBindings { get; }

    event EventHandler<HotKeyCommand>? CommandPressed;

    void Initialize(IntPtr windowHandle, IReadOnlyCollection<HotKeyBinding> bindings);

    void Apply(IReadOnlyCollection<HotKeyBinding> bindings);

    bool ProcessMessage(int message, IntPtr parameter);

    void SetCaptureActive(bool isActive);
}
