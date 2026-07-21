namespace AutoFlow.Core.HotKeys;

public sealed record HotKeyValidationIssue(HotKeyCommand? Command, string Message);

public sealed class HotKeyValidationResult
{
    public List<HotKeyValidationIssue> Issues { get; } = [];

    public bool IsValid => Issues.Count == 0;
}
