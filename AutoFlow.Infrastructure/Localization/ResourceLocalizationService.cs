using System.Collections.ObjectModel;
using System.Globalization;
using System.Resources;
using AutoFlow.Core.Localization;

namespace AutoFlow.Infrastructure.Localization;

public sealed class ResourceLocalizationService : ILocalizationService
{
    private const string DefaultCultureName = "zh-CN";

    private static readonly ResourceManager Resources = new(
        "AutoFlow.Infrastructure.Localization.Resources.Strings",
        typeof(ResourceLocalizationService).Assembly);

    private static readonly ReadOnlyCollection<string> SupportedCultures =
        Array.AsReadOnly([DefaultCultureName, "en-US"]);

    private CultureInfo _currentCulture;

    public ResourceLocalizationService(string requestedCultureName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(requestedCultureName);
        RequestedCultureName = requestedCultureName;

        CultureInfo? requestedCulture = null;

        try
        {
            requestedCulture = CultureInfo.GetCultureInfo(requestedCultureName);
        }
        catch (CultureNotFoundException)
        {
            // Invalid configuration is normally recovered by JsonConfigurationService.
        }

        var supportedCultureName = SupportedCultures.FirstOrDefault(
            cultureName => string.Equals(
                cultureName,
                requestedCulture?.Name,
                StringComparison.OrdinalIgnoreCase));

        CurrentCultureName = supportedCultureName ?? DefaultCultureName;
        UsedFallback = supportedCultureName is null;
        _currentCulture = CultureInfo.GetCultureInfo(CurrentCultureName);
    }

    public string RequestedCultureName { get; }

    public string CurrentCultureName { get; private set; }

    public bool UsedFallback { get; private set; }

    public IReadOnlyList<string> SupportedCultureNames => SupportedCultures;

    public event Action? CultureChanged;

    public string GetString(string resourceKey)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(resourceKey);

        return Resources.GetString(resourceKey, _currentCulture)
            ?? throw new InvalidOperationException($"缺少本地化资源键：{resourceKey}");
    }

    public void SetCulture(string cultureName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(cultureName);

        var supportedCultureName = SupportedCultures.FirstOrDefault(
            name => string.Equals(name, cultureName, StringComparison.OrdinalIgnoreCase));

        if (supportedCultureName is null)
        {
            throw new ArgumentException($"不支持的语言：{cultureName}");
        }

        if (string.Equals(CurrentCultureName, supportedCultureName, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        CurrentCultureName = supportedCultureName;
        UsedFallback = false;
        _currentCulture = CultureInfo.GetCultureInfo(supportedCultureName);
        CultureChanged?.Invoke();
    }
}
