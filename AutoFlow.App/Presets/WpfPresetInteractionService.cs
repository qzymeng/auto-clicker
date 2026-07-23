using System.Globalization;
using System.Windows;
using AutoFlow.Core.Automation.Presets;
using AutoFlow.Core.Localization;
using Microsoft.Win32;
using AutoFlow.App.Notifications;

namespace AutoFlow.App.Presets;

public sealed class WpfPresetInteractionService : IPresetInteractionService
{
    private readonly ILocalizationService _localizationService;
    private readonly Window _owner;
    private readonly string? _logDirectory;

    public WpfPresetInteractionService(
        Window owner,
        ILocalizationService localizationService,
        string? logDirectory = null)
    {
        _owner = owner ?? throw new ArgumentNullException(nameof(owner));
        _localizationService = localizationService
            ?? throw new ArgumentNullException(nameof(localizationService));
        _logDirectory = logDirectory;
    }

    public NewPresetInput? RequestNewPreset()
    {
        var dialog = new NewPresetDialog(_localizationService) { Owner = _owner };
        return dialog.ShowDialog() == true ? dialog.Result : null;
    }

    public UnsavedChangesChoice ConfirmUnsavedChanges(string presetName)
    {
        var dialog = new ThreeChoiceDialog(
            Get("PresetUnsavedDialogTitle"),
            string.Format(
                CultureInfo.CurrentCulture,
                Get("PresetUnsavedDialogMessageFormat"),
                presetName),
            Get("PresetSaveAndContinueButton"),
            Get("PresetDiscardButton"),
            Get("PresetCancelButton"))
        {
            Owner = _owner
        };
        _ = dialog.ShowDialog();
        return dialog.Result switch
        {
            ThreeChoiceDialogResult.Primary => UnsavedChangesChoice.Save,
            ThreeChoiceDialogResult.Secondary => UnsavedChangesChoice.Discard,
            _ => UnsavedChangesChoice.Cancel
        };
    }

    public string? SelectImportFile()
    {
        var dialog = new OpenFileDialog
        {
            Title = Get("PresetImportDialogTitle"),
            Filter = Get("PresetFileDialogFilter"),
            DefaultExt = ".autoflow",
            CheckFileExists = true,
            Multiselect = false
        };
        return dialog.ShowDialog(_owner) == true ? dialog.FileName : null;
    }

    public string? SelectExportFile(string suggestedFileName)
    {
        var dialog = new SaveFileDialog
        {
            Title = Get("PresetExportDialogTitle"),
            Filter = Get("PresetFileDialogFilter"),
            DefaultExt = ".autoflow",
            AddExtension = true,
            FileName = suggestedFileName,
            OverwritePrompt = true
        };
        return dialog.ShowDialog(_owner) == true ? dialog.FileName : null;
    }

    public PresetImportConflictResolution ConfirmImportConflict(string presetName)
    {
        var dialog = new ThreeChoiceDialog(
            Get("PresetImportConflictTitle"),
            string.Format(
                CultureInfo.CurrentCulture,
                Get("PresetImportConflictMessageFormat"),
                presetName),
            Get("PresetReplaceButton"),
            Get("PresetImportCopyButton"),
            Get("PresetCancelButton"))
        {
            Owner = _owner
        };
        _ = dialog.ShowDialog();
        return dialog.Result switch
        {
            ThreeChoiceDialogResult.Primary => PresetImportConflictResolution.Replace,
            ThreeChoiceDialogResult.Secondary => PresetImportConflictResolution.CreateCopy,
            _ => PresetImportConflictResolution.Cancel
        };
    }

    public bool ConfirmInfiniteExecutionRisk()
    {
        return MessageBox.Show(
            _owner,
            Get("ExecutionInfiniteRiskMessage"),
            Get("ExecutionInfiniteRiskTitle"),
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning) == MessageBoxResult.Yes;
    }

    public bool ConfirmMonitorNotFound(string monitorName)
    {
        var message = string.Format(
            System.Globalization.CultureInfo.CurrentCulture,
            Get("ExecutionMonitorNotFoundConfirmFormat"),
            monitorName);
        return MessageBox.Show(
            _owner,
            message,
            Get("ExecutionMonitorNotFoundTitle"),
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning) == MessageBoxResult.Yes;
    }

    public bool ConfirmDeletePreset(string presetName)
    {
        var message = string.Format(
            CultureInfo.CurrentCulture,
            Get("PresetDeleteConfirmMessageFormat"),
            presetName);
        return MessageBox.Show(
            _owner,
            message,
            Get("PresetDeleteConfirmTitle"),
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning) == MessageBoxResult.Yes;
    }

    public void ShowError(string message)
    {
        var dialog = new UserErrorDialog(
            new UserFacingError(
                Get("PresetErrorTitle"),
                message,
                "请按提示修正后重试；若问题持续，请复制详情并查看日志。",
                message),
            _logDirectory)
        {
            Owner = _owner
        };
        dialog.ShowDialog();
    }

    public void ShowInformation(string message)
    {
        MessageBox.Show(
            _owner,
            message,
            Get("PresetInformationTitle"),
            MessageBoxButton.OK,
            MessageBoxImage.Information);
    }

    private string Get(string resourceKey)
    {
        return _localizationService.GetString(resourceKey);
    }
}
