namespace AutoFlow.Core.Automation.Models;

public sealed class WindowTargetDefinition
{
    public string? ExecutablePath { get; set; }

    public string? ProcessName { get; set; }

    public string? WindowClassName { get; set; }

    public string? WindowTitle { get; set; }

    public WindowTitleMatchMode TitleMatchMode { get; set; } = WindowTitleMatchMode.Ignore;
}
