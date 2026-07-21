namespace AutoFlow.App.Tray;

public interface ITrayIconService : IDisposable
{
    event EventHandler? OpenRequested;
    event EventHandler? PauseRequested;
    event EventHandler? ResumeRequested;
    event EventHandler? StopRequested;
    event EventHandler? ExitRequested;

    void UpdateMenuState(TrayMenuState state);

    void ShowMinimizedNotification();

    void ShowNotification(string title, string message, bool isError = false);
}
