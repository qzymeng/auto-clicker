using System.Windows;
using AutoFlow.Core.Localization;
using AutoFlow.Core.Windows;

namespace AutoFlow.App.WindowTargets;

public partial class WindowTargetPickerDialog : Window
{
    private readonly ILocalizationService _localizationService;
    private readonly IWindowCatalogService _windowCatalogService;

    public WindowTargetPickerDialog(
        Window owner,
        IWindowCatalogService windowCatalogService,
        ILocalizationService localizationService)
    {
        Owner = owner ?? throw new ArgumentNullException(nameof(owner));
        _windowCatalogService = windowCatalogService
            ?? throw new ArgumentNullException(nameof(windowCatalogService));
        _localizationService = localizationService
            ?? throw new ArgumentNullException(nameof(localizationService));

        InitializeComponent();
        ApplyText();
        RefreshWindows();
    }

    public WindowSnapshot? SelectedWindow { get; private set; }

    public bool PickFromScreen { get; private set; }

    private void ApplyText()
    {
        Title = Get("WindowPickerTitle");
        HeadingTextBlock.Text = Get("WindowPickerHeading");
        DescriptionTextBlock.Text = Get("WindowPickerDescription");
        ScreenPickButton.Content = Get("WindowPickerScreenButton");
        RefreshButton.Content = Get("WindowPickerRefreshButton");
        CancelButton.Content = Get("WindowPickerCancelButton");
        ConfirmButton.Content = Get("WindowPickerConfirmButton");
    }

    private void RefreshWindows()
    {
        WindowList.ItemsSource = _windowCatalogService.GetVisibleWindows();
        WindowList.SelectedIndex = WindowList.Items.Count > 0 ? 0 : -1;
    }

    private void OnRefreshClick(object sender, RoutedEventArgs e) => RefreshWindows();

    private void OnConfirmClick(object sender, RoutedEventArgs e)
    {
        if (WindowList.SelectedItem is not WindowSnapshot selected)
        {
            MessageBox.Show(
                this,
                Get("WindowPickerSelectionRequired"),
                Title,
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            return;
        }

        SelectedWindow = selected;
        DialogResult = true;
    }

    private void OnScreenPickClick(object sender, RoutedEventArgs e)
    {
        PickFromScreen = true;
        Close();
    }

    private string Get(string key) => _localizationService.GetString(key);
}
