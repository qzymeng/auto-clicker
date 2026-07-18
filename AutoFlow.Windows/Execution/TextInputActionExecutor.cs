using AutoFlow.Core.Automation.Models;
using AutoFlow.Core.Execution;
using AutoFlow.Core.Input;

namespace AutoFlow.Windows.Execution;

public sealed class TextInputActionExecutor : IActionExecutor
{
    private static readonly ActionType[] SupportedTypes = [ActionType.TextInput];
    private readonly ITextInputService _textInputService;

    public TextInputActionExecutor(ITextInputService textInputService)
    {
        _textInputService = textInputService
            ?? throw new ArgumentNullException(nameof(textInputService));
    }

    public IReadOnlyCollection<ActionType> SupportedActionTypes => SupportedTypes;

    public Task<ActionResult> ExecuteAsync(
        AutomationAction action,
        AutomationExecutionContext context,
        CancellationToken cancellationToken)
    {
        if (action is not TextInputAction textInputAction)
        {
            return Task.FromResult(ActionResult.Failure("文本执行器收到不兼容的动作模型。"));
        }

        cancellationToken.ThrowIfCancellationRequested();
        _textInputService.InputText(textInputAction.Text);
        return Task.FromResult(ActionResult.Success());
    }
}
