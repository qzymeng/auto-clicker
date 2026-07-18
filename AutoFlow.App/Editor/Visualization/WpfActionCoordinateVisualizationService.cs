using System.Windows;
using AutoFlow.Core.Automation.Models;
using AutoFlow.Core.Displays;
using AutoFlow.Core.Localization;
using AutoFlow.Core.Windows;
using AutoFlow.Windows.Displays;
using AutomationMouseAction = AutoFlow.Core.Automation.Models.MouseAction;

namespace AutoFlow.App.Editor.Visualization;

public sealed class WpfActionCoordinateVisualizationService : IActionCoordinateVisualizationService
{
    private readonly Window _owner;
    private readonly IDisplayMonitorService _displayMonitorService;
    private readonly IWindowCatalogService _windowCatalogService;
    private readonly ILocalizationService _localizationService;
    private readonly NativeWindowBoundsService _windowBoundsService;
    private bool _isEditing;
    private bool _ownerIsClosing;

    public WpfActionCoordinateVisualizationService(
        Window owner,
        IDisplayMonitorService displayMonitorService,
        IWindowCatalogService windowCatalogService,
        ILocalizationService localizationService,
        NativeWindowBoundsService windowBoundsService)
    {
        _owner = owner ?? throw new ArgumentNullException(nameof(owner));
        _displayMonitorService = displayMonitorService
            ?? throw new ArgumentNullException(nameof(displayMonitorService));
        _windowCatalogService = windowCatalogService
            ?? throw new ArgumentNullException(nameof(windowCatalogService));
        _localizationService = localizationService
            ?? throw new ArgumentNullException(nameof(localizationService));
        _windowBoundsService = windowBoundsService
            ?? throw new ArgumentNullException(nameof(windowBoundsService));
        _owner.Closing += (_, _) => _ownerIsClosing = true;
    }

    public Task<bool> EditAsync(
        AutomationMouseAction action,
        AutomationPreset preset,
        CancellationToken cancellationToken = default)
    {
        if (_isEditing)
        {
            throw new InvalidOperationException(Get("CoordinateVisualizationAlreadyRunning"));
        }

        cancellationToken.ThrowIfCancellationRequested();
        var monitors = _displayMonitorService.GetMonitors();
        var clientBounds = ResolveClientBounds(preset);
        var session = new ActionCoordinateVisualizationSession(
            action,
            preset.TargetMode,
            monitors,
            clientBounds);
        var completion = new TaskCompletionSource<bool>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var overlays = new List<ActionCoordinateOverlayWindow>();
        CancellationTokenRegistration cancellationRegistration = default;
        _isEditing = true;

        void Complete(bool apply)
        {
            if (apply)
            {
                session.Apply();
            }

            if (!completion.TrySetResult(apply))
            {
                return;
            }

            cancellationRegistration.Dispose();
            foreach (var overlay in overlays)
            {
                overlay.Close();
            }

            _isEditing = false;
            RestoreOwner();
        }

        try
        {
            _owner.Hide();
            for (var index = 0; index < monitors.Count; index++)
            {
                var overlay = new ActionCoordinateOverlayWindow(
                    monitors[index],
                    session,
                    _windowBoundsService,
                    showsToolbar: index == 0,
                    Get("CoordinateVisualizationHeading"),
                    Get("CoordinateVisualizationHint"),
                    Get("CoordinateVisualizationApply"),
                    Get("CoordinateVisualizationCancel"));
                overlay.ApplyRequested += (_, _) => Complete(true);
                overlay.CancelRequested += (_, _) => Complete(false);
                overlays.Add(overlay);
                overlay.Show();
            }

            overlays[0].Activate();
            if (cancellationToken.CanBeCanceled)
            {
                cancellationRegistration = cancellationToken.Register(
                    () => _owner.Dispatcher.BeginInvoke(() => Complete(false)));
            }
        }
        catch
        {
            foreach (var overlay in overlays)
            {
                overlay.Close();
            }

            _isEditing = false;
            RestoreOwner();
            throw;
        }

        return completion.Task;
    }

    private WindowClientBounds? ResolveClientBounds(AutomationPreset preset)
    {
        if (preset.TargetMode != TargetMode.WindowBound)
        {
            return null;
        }

        if (preset.WindowTarget is null)
        {
            throw new InvalidOperationException(Get("CoordinateVisualizationWindowTargetMissing"));
        }

        var match = WindowTargetMatcher.Match(
            preset.WindowTarget,
            _windowCatalogService.GetVisibleWindows());
        if (match.Status != WindowTargetMatchStatus.Matched || match.Window is null)
        {
            var key = match.Status == WindowTargetMatchStatus.Ambiguous
                ? "CoordinateVisualizationWindowAmbiguous"
                : "CoordinateVisualizationWindowNotFound";
            throw new InvalidOperationException(Get(key));
        }

        return match.Window.ClientBounds;
    }

    private void RestoreOwner()
    {
        if (_ownerIsClosing || !_owner.IsLoaded)
        {
            return;
        }

        _owner.Show();
        _owner.Activate();
    }

    private string Get(string key) => _localizationService.GetString(key);
}
