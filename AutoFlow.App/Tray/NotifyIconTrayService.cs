using System.IO;
using AutoFlow.Core.Localization;
using AutoFlow.Core.Execution;
using Drawing = System.Drawing;
using Forms = System.Windows.Forms;

namespace AutoFlow.App.Tray;

public sealed class NotifyIconTrayService : ITrayIconService
{
    private readonly Forms.NotifyIcon _notifyIcon;
    private readonly Forms.ToolStripMenuItem _pauseItem;
    private readonly Forms.ToolStripMenuItem _resumeItem;
    private readonly Forms.ToolStripMenuItem _stopItem;
    private readonly string _notificationTitle;
    private readonly string _notificationText;
    private bool _disposed;

    public NotifyIconTrayService(ILocalizationService localizationService)
    {
        ArgumentNullException.ThrowIfNull(localizationService);

        var openItem = new Forms.ToolStripMenuItem(localizationService.GetString("TrayOpen"));
        _pauseItem = new Forms.ToolStripMenuItem(localizationService.GetString("TrayPause"));
        _resumeItem = new Forms.ToolStripMenuItem(localizationService.GetString("TrayResume"));
        _stopItem = new Forms.ToolStripMenuItem(localizationService.GetString("TrayStop"));
        var exitItem = new Forms.ToolStripMenuItem(localizationService.GetString("TrayExit"));

        openItem.Click += (_, _) => OpenRequested?.Invoke(this, EventArgs.Empty);
        _pauseItem.Click += (_, _) => PauseRequested?.Invoke(this, EventArgs.Empty);
        _resumeItem.Click += (_, _) => ResumeRequested?.Invoke(this, EventArgs.Empty);
        _stopItem.Click += (_, _) => StopRequested?.Invoke(this, EventArgs.Empty);
        exitItem.Click += (_, _) => ExitRequested?.Invoke(this, EventArgs.Empty);

        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add(openItem);
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add(_pauseItem);
        menu.Items.Add(_resumeItem);
        menu.Items.Add(_stopItem);
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add(exitItem);

        var trayIconPath = Path.Combine(AppContext.BaseDirectory, "Resources", "tray.ico");
        var trayIcon = File.Exists(trayIconPath)
            ? new Drawing.Icon(trayIconPath)
            : Drawing.SystemIcons.Application;

        _notifyIcon = new Forms.NotifyIcon
        {
            Text = "Actorym 轻序",
            Icon = trayIcon,
            ContextMenuStrip = menu,
            Visible = true
        };
        _notifyIcon.DoubleClick += (_, _) => OpenRequested?.Invoke(this, EventArgs.Empty);
        _notificationTitle = localizationService.GetString("TrayNotificationTitle");
        _notificationText = localizationService.GetString("TrayNotificationText");
        UpdateMenuState(TrayMenuState.FromExecutionState(ExecutionState.Idle));
    }

    public event EventHandler? OpenRequested;
    public event EventHandler? PauseRequested;
    public event EventHandler? ResumeRequested;
    public event EventHandler? StopRequested;
    public event EventHandler? ExitRequested;

    public void UpdateMenuState(TrayMenuState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (_disposed)
        {
            return;
        }

        _pauseItem.Enabled = state.CanPause;
        _resumeItem.Enabled = state.CanResume;
        _stopItem.Enabled = state.CanStop;
    }

    public void ShowMinimizedNotification()
    {
        if (_disposed)
        {
            return;
        }

        _notifyIcon.ShowBalloonTip(
            3000,
            _notificationTitle,
            _notificationText,
            Forms.ToolTipIcon.Info);
    }

    public void ShowNotification(string title, string message, bool isError = false)
    {
        if (_disposed) return;
        _notifyIcon.ShowBalloonTip(
            5000,
            title,
            message,
            isError ? Forms.ToolTipIcon.Error : Forms.ToolTipIcon.Info);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _notifyIcon.Visible = false;
        _notifyIcon.ContextMenuStrip?.Dispose();
        _notifyIcon.Dispose();
    }
}
