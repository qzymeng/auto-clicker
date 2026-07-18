using AutoFlow.Core.Automation.Models;

namespace AutoFlow.Core.Windows;

public enum WindowTargetMatchStatus
{
    Matched,
    NotFound,
    Ambiguous
}

public sealed record WindowTargetMatchResult(
    WindowTargetMatchStatus Status,
    WindowSnapshot? Window,
    IReadOnlyList<WindowSnapshot> Candidates);

public static class WindowTargetMatcher
{
    public static WindowTargetMatchResult Match(
        WindowTargetDefinition target,
        IEnumerable<WindowSnapshot> windows)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(windows);

        var matches = windows.Where(window => Matches(target, window)).ToArray();
        return matches.Length switch
        {
            0 => new WindowTargetMatchResult(WindowTargetMatchStatus.NotFound, null, matches),
            1 => new WindowTargetMatchResult(WindowTargetMatchStatus.Matched, matches[0], matches),
            _ => new WindowTargetMatchResult(WindowTargetMatchStatus.Ambiguous, null, matches)
        };
    }

    private static bool Matches(WindowTargetDefinition target, WindowSnapshot window)
    {
        return MatchesOptional(target.ExecutablePath, window.ExecutablePath) &&
            MatchesOptional(target.ProcessName, window.ProcessName) &&
            MatchesOptional(target.WindowClassName, window.ClassName) &&
            MatchesTitle(target, window.Title);
    }

    private static bool MatchesOptional(string? expected, string? actual)
    {
        return string.IsNullOrWhiteSpace(expected) ||
            string.Equals(expected, actual, StringComparison.OrdinalIgnoreCase);
    }

    private static bool MatchesTitle(WindowTargetDefinition target, string actual)
    {
        if (target.TitleMatchMode == WindowTitleMatchMode.Ignore ||
            string.IsNullOrWhiteSpace(target.WindowTitle))
        {
            return true;
        }

        return target.TitleMatchMode == WindowTitleMatchMode.Contains
            ? actual.Contains(target.WindowTitle, StringComparison.OrdinalIgnoreCase)
            : string.Equals(target.WindowTitle, actual, StringComparison.OrdinalIgnoreCase);
    }
}
