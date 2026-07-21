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

    public void Capture(HotKeyModifiers modifiers, VirtualKey key)
    {
        _modifiers = modifiers;
        _key = key;
        OnPropertyChanged(nameof(DisplayText));
    }

    public void Clear()
    {
        _modifiers = HotKeyModifiers.None;
        _key = null;
        OnPropertyChanged(nameof(DisplayText));
    }

    public void Reset(HotKeyBinding binding)
    {
        _modifiers = binding.Modifiers;
        _key = binding.Key;
        OnPropertyChanged(nameof(DisplayText));
    }

    public HotKeyBinding ToBinding() => new()
    {
        Command = Command,
        Modifiers = _modifiers,
        Key = _key
    };
}
