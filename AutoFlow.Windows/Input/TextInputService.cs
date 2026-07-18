using AutoFlow.Core.Input;
using AutoFlow.Windows.Native;

namespace AutoFlow.Windows.Input;

public sealed class TextInputService : ITextInputService
{
    private const int MaximumInputsPerBatch = 512;
    private readonly INativeInputSender _sender;

    public TextInputService()
        : this(new SendInputNativeSender())
    {
    }

    internal TextInputService(INativeInputSender sender)
    {
        _sender = sender ?? throw new ArgumentNullException(nameof(sender));
    }

    public void InputText(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        if (text.Length == 0)
        {
            return;
        }

        var inputs = new List<NativeInput>(Math.Min(text.Length * 2, MaximumInputsPerBatch));

        for (var index = 0; index < text.Length; index++)
        {
            var character = text[index];

            if (character == '\r')
            {
                if (index + 1 < text.Length && text[index + 1] == '\n')
                {
                    index++;
                }

                AddEnter(inputs);
            }
            else if (character == '\n')
            {
                AddEnter(inputs);
            }
            else
            {
                inputs.Add(NativeInputFactory.CreateUnicode(character, isKeyUp: false));
                inputs.Add(NativeInputFactory.CreateUnicode(character, isKeyUp: true));
            }

            if (inputs.Count >= MaximumInputsPerBatch)
            {
                Flush(inputs);
            }
        }

        Flush(inputs);
    }

    private static void AddEnter(List<NativeInput> inputs)
    {
        inputs.Add(NativeInputFactory.CreateKeyboard(VirtualKey.Enter, isKeyUp: false));
        inputs.Add(NativeInputFactory.CreateKeyboard(VirtualKey.Enter, isKeyUp: true));
    }

    private void Flush(List<NativeInput> inputs)
    {
        if (inputs.Count == 0)
        {
            return;
        }

        _sender.Send([.. inputs]);
        inputs.Clear();
    }
}
