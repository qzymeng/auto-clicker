using System.ComponentModel;
using AutoFlow.Core.HotKeys;
using AutoFlow.Windows.Native;

namespace AutoFlow.Windows.HotKeys;

internal interface IHotKeyNativeApi
{
    bool RegisterHotKey(IntPtr windowHandle, int id, uint modifiers, uint virtualKey);

    bool UnregisterHotKey(IntPtr windowHandle, int id);
}

internal sealed class HotKeyNativeApi : IHotKeyNativeApi
{
    public bool RegisterHotKey(IntPtr windowHandle, int id, uint modifiers, uint virtualKey) =>
        NativeMethods.RegisterHotKey(windowHandle, id, modifiers, virtualKey);

    public bool UnregisterHotKey(IntPtr windowHandle, int id) =>
        NativeMethods.UnregisterHotKey(windowHandle, id);
}

public sealed class GlobalHotKeyService : IDisposable
{
    public const int WmHotKey = 0x0312;
    private const int FirstId = 0x4200;
    private const uint ModNoRepeat = 0x4000;
    private readonly IHotKeyNativeApi _nativeApi;
    private readonly HotKeyBindingValidator _validator = new();
    private List<HotKeyBinding> _registered = [];
    private IntPtr _windowHandle;
    private bool _disposed;

    public GlobalHotKeyService() : this(new HotKeyNativeApi())
    {
    }

    internal GlobalHotKeyService(IHotKeyNativeApi nativeApi)
    {
        _nativeApi = nativeApi ?? throw new ArgumentNullException(nameof(nativeApi));
    }

    public IReadOnlyList<HotKeyBinding> RegisteredBindings => _registered;

    public void Apply(IntPtr windowHandle, IReadOnlyCollection<HotKeyBinding> bindings)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (windowHandle == IntPtr.Zero)
        {
            throw new ArgumentException("A valid window handle is required.", nameof(windowHandle));
        }

        var validation = _validator.Validate(bindings);
        if (!validation.IsValid)
        {
            throw new InvalidOperationException(validation.Issues[0].Message);
        }

        var candidate = bindings.Select(binding => binding.Clone()).ToList();
        var previous = _registered.Select(binding => binding.Clone()).ToList();
        var previousHandle = _windowHandle;
        UnregisterAll();

        try
        {
            RegisterAll(windowHandle, candidate);
            _registered = candidate;
            _windowHandle = windowHandle;
        }
        catch
        {
            UnregisterAll(windowHandle, candidate);
            if (previous.Count > 0 && previousHandle != IntPtr.Zero)
            {
                RegisterAll(previousHandle, previous);
                _registered = previous;
                _windowHandle = previousHandle;
            }

            throw;
        }
    }

    public bool TryGetCommand(int message, IntPtr parameter, out HotKeyCommand command)
    {
        command = default;
        if (message != WmHotKey)
        {
            return false;
        }

        var id = parameter.ToInt32();
        if (id < FirstId || id >= FirstId + Enum.GetValues<HotKeyCommand>().Length)
        {
            return false;
        }

        var resolvedCommand = (HotKeyCommand)(id - FirstId);
        command = resolvedCommand;
        return _registered.Any(binding =>
            binding.Command == resolvedCommand && binding.IsEnabled);
    }

    public void UnregisterAll()
    {
        UnregisterAll(_windowHandle, _registered);
        _registered = [];
        _windowHandle = IntPtr.Zero;
    }

    public void Dispose()
    {
        if (_disposed) return;
        UnregisterAll();
        _disposed = true;
    }

    private void RegisterAll(IntPtr windowHandle, IReadOnlyCollection<HotKeyBinding> bindings)
    {
        foreach (var binding in bindings.Where(binding => binding.IsEnabled))
        {
            var modifiers = (uint)binding.Modifiers | ModNoRepeat;
            if (!_nativeApi.RegisterHotKey(
                    windowHandle,
                    FirstId + (int)binding.Command,
                    modifiers,
                    (uint)binding.Key!.Value))
            {
                throw new Win32Exception($"快捷键 {binding} 已被系统或其他程序占用。");
            }
        }
    }

    private void UnregisterAll(IntPtr windowHandle, IEnumerable<HotKeyBinding> bindings)
    {
        if (windowHandle == IntPtr.Zero) return;
        foreach (var binding in bindings.Where(binding => binding.IsEnabled))
        {
            _nativeApi.UnregisterHotKey(windowHandle, FirstId + (int)binding.Command);
        }
    }
}
