namespace AutoFlow.Core.HotKeys;

public sealed class HotKeyBindingValidator
{
    private const HotKeyModifiers SupportedModifiers =
        HotKeyModifiers.Alt | HotKeyModifiers.Control |
        HotKeyModifiers.Shift | HotKeyModifiers.Windows;

    public HotKeyValidationResult Validate(IReadOnlyCollection<HotKeyBinding>? bindings)
    {
        var result = new HotKeyValidationResult();
        if (bindings is null)
        {
            result.Issues.Add(new(null, "快捷键配置不能为空。"));
            return result;
        }

        foreach (var command in Enum.GetValues<HotKeyCommand>())
        {
            if (bindings.Count(binding => binding.Command == command) != 1)
            {
                result.Issues.Add(new(command, $"{command} 必须且只能配置一次。"));
            }
        }

        foreach (var binding in bindings.Where(binding => binding.Key.HasValue))
        {
            if (binding.Modifiers == HotKeyModifiers.None ||
                (binding.Modifiers & ~SupportedModifiers) != 0)
            {
                result.Issues.Add(new(binding.Command, "全局快捷键必须包含有效修饰键。"));
            }

            if (!Enum.IsDefined(binding.Key!.Value))
            {
                result.Issues.Add(new(binding.Command, "快捷键包含未知按键。"));
            }
            else if (binding.Key.Value is AutoFlow.Core.Input.VirtualKey.Control or
                AutoFlow.Core.Input.VirtualKey.LeftControl or AutoFlow.Core.Input.VirtualKey.RightControl or
                AutoFlow.Core.Input.VirtualKey.Alt or AutoFlow.Core.Input.VirtualKey.LeftAlt or
                AutoFlow.Core.Input.VirtualKey.RightAlt or AutoFlow.Core.Input.VirtualKey.Shift or
                AutoFlow.Core.Input.VirtualKey.LeftShift or AutoFlow.Core.Input.VirtualKey.RightShift or
                AutoFlow.Core.Input.VirtualKey.LeftWindows or AutoFlow.Core.Input.VirtualKey.RightWindows)
            {
                result.Issues.Add(new(binding.Command, "修饰键不能作为快捷键的主按键。"));
            }
        }

        var duplicates = bindings
            .Where(binding => binding.Key.HasValue)
            .GroupBy(binding => (binding.Modifiers, binding.Key))
            .Where(group => group.Count() > 1);
        foreach (var duplicate in duplicates)
        {
            foreach (var binding in duplicate)
            {
                result.Issues.Add(new(binding.Command, $"快捷键 {binding} 与其他命令重复。"));
            }
        }

        return result;
    }
}
