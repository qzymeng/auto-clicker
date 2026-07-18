using System.Windows;

namespace AutoFlow.App.Presets;

public enum ThreeChoiceDialogResult
{
    Primary,
    Secondary,
    Cancel
}

public partial class ThreeChoiceDialog : Window
{
    public ThreeChoiceDialog(
        string dialogTitle,
        string message,
        string primaryButtonText,
        string secondaryButtonText,
        string cancelButtonText)
    {
        InitializeComponent();
        DataContext = new
        {
            DialogTitle = dialogTitle,
            Message = message,
            PrimaryButtonText = primaryButtonText,
            SecondaryButtonText = secondaryButtonText,
            CancelButtonText = cancelButtonText
        };
    }

    public ThreeChoiceDialogResult Result { get; private set; } =
        ThreeChoiceDialogResult.Cancel;

    private void OnPrimaryClick(object sender, RoutedEventArgs e)
    {
        Result = ThreeChoiceDialogResult.Primary;
        DialogResult = true;
    }

    private void OnSecondaryClick(object sender, RoutedEventArgs e)
    {
        Result = ThreeChoiceDialogResult.Secondary;
        DialogResult = true;
    }

    private void OnCancelClick(object sender, RoutedEventArgs e)
    {
        Result = ThreeChoiceDialogResult.Cancel;
        DialogResult = false;
    }
}
