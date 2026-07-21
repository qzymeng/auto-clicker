using System.Diagnostics;
using System.IO;
using System.Windows;

namespace AutoFlow.App.Notifications;

public partial class UserErrorDialog : Window
{
    private readonly string? _logDirectory;

    public UserErrorDialog(UserFacingError error, string? logDirectory = null)
    {
        ArgumentNullException.ThrowIfNull(error);
        InitializeComponent();
        Title = error.Title;
        TitleText.Text = error.Title;
        MessageText.Text = error.Message;
        SuggestionText.Text = error.SuggestedAction;
        DetailsText.Text = error.TechnicalDetails;
        _logDirectory = logDirectory;
        OpenLogsButton.IsEnabled = !string.IsNullOrWhiteSpace(logDirectory);
    }

    private void OnCopyClick(object sender, RoutedEventArgs e)
    {
        try { Clipboard.SetText(DetailsText.Text); } catch { }
    }

    private void OnOpenLogsClick(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_logDirectory)) return;
        Directory.CreateDirectory(_logDirectory);
        Process.Start(new ProcessStartInfo("explorer.exe", $"\"{_logDirectory}\"")
        {
            UseShellExecute = true
        });
    }

    private void OnCloseClick(object sender, RoutedEventArgs e) => Close();
}
