using AutoFlow.Core.Input;

namespace AutoFlow.Core.HotKeys;

public static class HotKeyDefaults
{
    public static List<HotKeyBinding> Create() =>
    [
        Create(HotKeyCommand.StartTask, HotKeyModifiers.Control | HotKeyModifiers.Alt, VirtualKey.F8),
        Create(HotKeyCommand.PauseTask, HotKeyModifiers.Control | HotKeyModifiers.Alt, VirtualKey.F9),
        Create(HotKeyCommand.ResumeTask, HotKeyModifiers.Control | HotKeyModifiers.Alt, VirtualKey.F10),
        Create(HotKeyCommand.StopTask, HotKeyModifiers.Control | HotKeyModifiers.Alt, VirtualKey.F11),
        Create(HotKeyCommand.StartRecording, HotKeyModifiers.Control | HotKeyModifiers.Shift, VirtualKey.F11),
        Create(HotKeyCommand.StopRecording, HotKeyModifiers.Control | HotKeyModifiers.Alt, VirtualKey.F12),
        Create(HotKeyCommand.ConfirmCoordinate, HotKeyModifiers.Control | HotKeyModifiers.Shift, VirtualKey.F12)
    ];

    private static HotKeyBinding Create(
        HotKeyCommand command,
        HotKeyModifiers modifiers,
        VirtualKey key) => new() { Command = command, Modifiers = modifiers, Key = key };
}
