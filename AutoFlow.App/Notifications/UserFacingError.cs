namespace AutoFlow.App.Notifications;

public sealed record UserFacingError(
    string Title,
    string Message,
    string SuggestedAction,
    string TechnicalDetails,
    bool IsCritical = false);
