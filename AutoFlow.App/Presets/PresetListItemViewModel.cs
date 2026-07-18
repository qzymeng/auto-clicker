using System.Globalization;
using AutoFlow.Core.Automation.Presets;

namespace AutoFlow.App.Presets;

public sealed class PresetListItemViewModel
{
    public PresetListItemViewModel(
        PresetSummary summary,
        string emptyDescriptionText,
        string updatedFormat,
        string createdFormat,
        CultureInfo culture,
        TimeZoneInfo timeZone)
    {
        Summary = summary ?? throw new ArgumentNullException(nameof(summary));
        ArgumentException.ThrowIfNullOrWhiteSpace(emptyDescriptionText);
        ArgumentException.ThrowIfNullOrWhiteSpace(updatedFormat);
        ArgumentException.ThrowIfNullOrWhiteSpace(createdFormat);
        ArgumentNullException.ThrowIfNull(culture);
        ArgumentNullException.ThrowIfNull(timeZone);

        UsesDescriptionFallback = string.IsNullOrWhiteSpace(summary.Description);
        DescriptionPreview = UsesDescriptionFallback
            ? emptyDescriptionText
            : summary.Description!.Trim();

        var updatedAt = TimeZoneInfo.ConvertTime(summary.UpdatedAtUtc, timeZone);
        var createdAt = TimeZoneInfo.ConvertTime(summary.CreatedAtUtc, timeZone);
        UpdatedText = string.Format(culture, updatedFormat, updatedAt);
        CreatedText = string.Format(culture, createdFormat, createdAt);
    }

    public PresetSummary Summary { get; }

    public string Name => Summary.Name;

    public string DescriptionPreview { get; }

    public bool UsesDescriptionFallback { get; }

    public string UpdatedText { get; }

    public string CreatedText { get; }
}
