using AutoFlow.Core.Configuration;

namespace AutoFlow.App;

public enum WindowCloseAction
{
    HideToTray,
    Close
}

public static class WindowClosePolicy
{
    public static WindowCloseAction Decide(CloseBehavior closeBehavior, bool explicitExit) =>
        !explicitExit && closeBehavior == CloseBehavior.MinimizeToTray
            ? WindowCloseAction.HideToTray
            : WindowCloseAction.Close;
}
