using AutoFlow.Core.HotKeys;
using AutoFlow.Windows.HotKeys;

namespace AutoFlow.App.HotKeys;

public sealed class HotKeyRegistrationController : IHotKeyRegistrationController
{
    private readonly GlobalHotKeyService _service;
    private IntPtr _windowHandle;
    private bool _isCaptureActive;

    public HotKeyRegistrationController() : this(new GlobalHotKeyService())
    {
    }

    internal HotKeyRegistrationController(GlobalHotKeyService service)
    {
        _service = service ?? throw new ArgumentNullException(nameof(service));
    }

    public IReadOnlyList<HotKeyBinding> CurrentBindings => _service.RegisteredBindings;

    public event EventHandler<HotKeyCommand>? CommandPressed;

    public void Initialize(IntPtr windowHandle, IReadOnlyCollection<HotKeyBinding> bindings)
    {
        _windowHandle = windowHandle;
        _service.Apply(windowHandle, bindings);
    }

    public void Apply(IReadOnlyCollection<HotKeyBinding> bindings)
    {
        if (_windowHandle == IntPtr.Zero)
        {
            throw new InvalidOperationException("快捷键服务尚未初始化。");
        }

        _service.Apply(_windowHandle, bindings);
    }

    public bool ProcessMessage(int message, IntPtr parameter)
    {
        if (!_service.TryGetCommand(message, parameter, out var command))
        {
            return false;
        }

        if (!_isCaptureActive)
        {
            CommandPressed?.Invoke(this, command);
        }

        return true;
    }

    public void SetCaptureActive(bool isActive) => _isCaptureActive = isActive;

    public void Dispose() => _service.Dispose();
}
