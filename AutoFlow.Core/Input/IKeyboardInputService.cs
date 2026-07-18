namespace AutoFlow.Core.Input;

public interface IKeyboardInputService
{
    void KeyDown(VirtualKey key);

    void KeyUp(VirtualKey key);

    void PressKey(VirtualKey key);

    void PressChord(IReadOnlyList<VirtualKey> keys);
}
