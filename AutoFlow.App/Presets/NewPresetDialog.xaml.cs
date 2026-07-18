using System.Windows;
using AutoFlow.App.ViewModels;
using AutoFlow.Core.Localization;

namespace AutoFlow.App.Presets;

public partial class NewPresetDialog : Window
{
    private readonly NewPresetDialogViewModel _viewModel;

    public NewPresetDialog(ILocalizationService localizationService)
    {
        ArgumentNullException.ThrowIfNull(localizationService);

        InitializeComponent();
        _viewModel = new NewPresetDialogViewModel(localizationService);
        DataContext = _viewModel;
        Loaded += (_, _) => NameTextBox.Focus();
    }

    public NewPresetInput? Result { get; private set; }

    private void OnCreateClick(object sender, RoutedEventArgs e)
    {
        if (!_viewModel.Validate())
        {
            NameTextBox.Focus();
            return;
        }

        Result = new NewPresetInput(
            _viewModel.PresetName.Trim(),
            string.IsNullOrWhiteSpace(_viewModel.PresetDescription)
                ? null
                : _viewModel.PresetDescription.Trim());
        DialogResult = true;
    }

    private void OnCancelClick(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }

    private sealed class NewPresetDialogViewModel : ObservableObject
    {
        private readonly string _nameRequiredMessage;
        private string _presetDescription = string.Empty;
        private string _presetName = string.Empty;
        private string _validationMessage = string.Empty;

        public NewPresetDialogViewModel(ILocalizationService localizationService)
        {
            DialogTitle = localizationService.GetString("PresetNewDialogTitle");
            NameLabel = localizationService.GetString("PresetNameLabel");
            DescriptionLabel = localizationService.GetString("PresetDescriptionLabel");
            CreateButtonText = localizationService.GetString("PresetCreateButton");
            CancelButtonText = localizationService.GetString("PresetCancelButton");
            _nameRequiredMessage = localizationService.GetString("PresetNameRequired");
        }

        public string DialogTitle { get; }

        public string NameLabel { get; }

        public string DescriptionLabel { get; }

        public string CreateButtonText { get; }

        public string CancelButtonText { get; }

        public string PresetName
        {
            get => _presetName;
            set => SetProperty(ref _presetName, value);
        }

        public string PresetDescription
        {
            get => _presetDescription;
            set => SetProperty(ref _presetDescription, value);
        }

        public string ValidationMessage
        {
            get => _validationMessage;
            private set => SetProperty(ref _validationMessage, value);
        }

        public bool Validate()
        {
            ValidationMessage = string.IsNullOrWhiteSpace(PresetName)
                ? _nameRequiredMessage
                : string.Empty;
            return ValidationMessage.Length == 0;
        }
    }
}
