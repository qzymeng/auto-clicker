using System.Globalization;
using System.Windows.Input;
using AutoFlow.App.Editor;
using AutoFlow.Core.Automation.Presets;

namespace AutoFlow.App.Presets;

public sealed class PresetListItemViewModel
{
    private readonly Func<PresetListItemViewModel, Task>? _deleteAction;

    public PresetListItemViewModel(
        PresetSummary summary,
        string emptyDescriptionText,
        string updatedFormat,
        string createdFormat,
        CultureInfo culture,
        TimeZoneInfo timeZone,
        Func<PresetListItemViewModel, Task>? deleteAction = null)
    {
        Summary = summary ?? throw new ArgumentNullException(nameof(summary));
        ArgumentException.ThrowIfNullOrWhiteSpace(emptyDescriptionText);
        ArgumentException.ThrowIfNullOrWhiteSpace(updatedFormat);
        ArgumentException.ThrowIfNullOrWhiteSpace(createdFormat);
        ArgumentNullException.ThrowIfNull(culture);
        ArgumentNullException.ThrowIfNull(timeZone);
        _deleteAction = deleteAction;

        UsesDescriptionFallback = string.IsNullOrWhiteSpace(summary.Description);
        DescriptionPreview = UsesDescriptionFallback
            ? emptyDescriptionText
            : summary.Description!.Trim();

        var updatedAt = TimeZoneInfo.ConvertTime(summary.UpdatedAtUtc, timeZone);
        var createdAt = TimeZoneInfo.ConvertTime(summary.CreatedAtUtc, timeZone);
        UpdatedText = string.Format(culture, updatedFormat, updatedAt);
        CreatedText = string.Format(culture, createdFormat, createdAt);

        DeleteCommand = _deleteAction is not null
            ? new AsyncRelayCommand(DeleteAsync)
            : null;
    }

    public PresetSummary Summary { get; }

    public string Name => Summary.Name;

    public string DescriptionPreview { get; }

    public bool UsesDescriptionFallback { get; }

    public string UpdatedText { get; }

    public string CreatedText { get; }

    public ICommand? DeleteCommand { get; }

    private async Task DeleteAsync()
    {
        if (_deleteAction is not null)
        {
            await _deleteAction(this);
        }
    }
}
