namespace AutoFlow.Core.Localization;

public interface ILocalizationService
{
    string RequestedCultureName { get; }

    string CurrentCultureName { get; }

    bool UsedFallback { get; }

    IReadOnlyList<string> SupportedCultureNames { get; }

    string GetString(string resourceKey);

    void SetCulture(string cultureName);

    event Action? CultureChanged;
}
