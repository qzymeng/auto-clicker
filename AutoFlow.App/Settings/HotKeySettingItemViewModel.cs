using AutoFlow.App.ViewModels;
using AutoFlow.Core.HotKeys;
using AutoFlow.Core.Input;

namespace AutoFlow.App.Settings;

public sealed class HotKeySettingItemViewModel : ObservableObject
{
    private HotKeyModifiers _modifiers;
    private VirtualKey? _key;

    public HotKeySettingItemViewModel(HotKeyBinding binding, string label)
    {
        ArgumentNullException.ThrowIfNull(binding);
        Command = binding.Command;
        Label = label;
        _modifiers = binding.Modifiers;
        _key = binding.Key;
    }

    public HotKeyCommand Command { get; }

    public string Label { get; }

    public string DisplayText => ToBinding().ToString();

    /// <summary>
    /// Raised when the hotkey binding changes (Capture, Clear, or Reset).
    /// </summary>
    public event Action? BindingChanged;

    public void Capture(HotKeyModifiers modifiers, VirtualKey key)
    {
        _modifiers = modifiers;
        _key = key;
        OnPropertyChanged(nameof(DisplayText));
        BindingChanged?.Invoke();
    }

    public void Clear()
    {
        _modifiers = HotKeyModifiers.None;
        _key = null;
        OnPropertyChanged(nameof(DisplayText));
        BindingChanged?.Invoke();
    }

    public void Reset(HotKeyBinding binding)
    {
        _modifiers = binding.Modifiers;
        _key = binding.Key;
        OnPropertyChanged(nameof(DisplayText));
        BindingChanged?.Invoke();
    }

    public HotKeyBinding ToBinding() => new()
    {
        Command = Command,
        Modifiers = _modifiers,
        Key = _key
    };
}
