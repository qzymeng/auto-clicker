namespace AutoFlow.Core.Automation.Presets;

public sealed record PresetSummary(
    Guid Id,
    string Name,
    string? Description,
    string Category,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc);

public sealed record PresetCatalogIssue(string FilePath, string Message);

public sealed record PresetCatalogResult(
    IReadOnlyList<PresetSummary> Presets,
    IReadOnlyList<PresetCatalogIssue> Issues);
