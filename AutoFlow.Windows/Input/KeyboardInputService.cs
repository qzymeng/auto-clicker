using AutoFlow.Core.Input;
using AutoFlow.Windows.Native;

namespace AutoFlow.Windows.Input;

public sealed class KeyboardInputService : IKeyboardInputService
{
    private readonly INativeInputSender _sender;

    public KeyboardInputService()
        : this(new SendInputNativeSender())
    {
    }

    internal KeyboardInputService(INativeInputSender sender)
    {
        _sender = sender ?? throw new ArgumentNullException(nameof(sender));
    }

    public void KeyDown(VirtualKey key)
    {
        ValidateKey(key);
        _sender.Send([NativeInputFactory.CreateKeyboard(key, isKeyUp: false)]);
    }

    public void KeyUp(VirtualKey key)
    {
        ValidateKey(key);
        _sender.Send([NativeInputFactory.CreateKeyboard(key, isKeyUp: true)]);
    }

    public void PressKey(VirtualKey key)
    {
        ValidateKey(key);
        _sender.Send(
        [
            NativeInputFactory.CreateKeyboard(key, isKeyUp: false),
            NativeInputFactory.CreateKeyboard(key, isKeyUp: true)
        ]);
    }

    public void PressChord(IReadOnlyList<VirtualKey> keys)
    {
        ArgumentNullException.ThrowIfNull(keys);

        if (keys.Count is < 1 or > 16)
        {
            throw new ArgumentOutOfRangeException(nameof(keys), keys.Count, "组合键必须包含 1 到 16 个按键。");
        }

        foreach (var key in keys)
        {
            ValidateKey(key);
        }

        var inputs = new NativeInput[keys.Count * 2];

        for (var index = 0; index < keys.Count; index++)
        {
            inputs[index] = NativeInputFactory.CreateKeyboard(keys[index], isKeyUp: false);
            inputs[keys.Count + index] = NativeInputFactory.CreateKeyboard(
                keys[keys.Count - index - 1],
                isKeyUp: true);
        }

        _sender.Send(inputs);
    }

    private static void ValidateKey(VirtualKey key)
    {
        if (!Enum.IsDefined(key))
        {
            throw new ArgumentOutOfRangeException(nameof(key), key, "不支持的虚拟键。");
        }
    }
}
