using System.Globalization;
using System.Windows;
using AutoFlow.Core.Automation.Models;
using AutoFlow.Core.Displays;
using AutoFlow.Core.Localization;
using AutoFlow.Windows.Displays;
using AutoFlow.Core.Windows;

namespace AutoFlow.App.Editor;

public sealed class OverlayCoordinatePickerService : ICoordinatePickerService
{
    private readonly Window _owner;
    private readonly IDisplayMonitorService _displayMonitorService;
    private readonly ILocalizationService _localizationService;
    private readonly NativeWindowBoundsService _windowBoundsService;
    private readonly IWindowCatalogService? _windowCatalogService;
    private bool _isPicking;
    private List<CoordinatePickerOverlayWindow> _activeOverlays = [];

    public OverlayCoordinatePickerService(
        Window owner,
        IDisplayMonitorService displayMonitorService,
        ILocalizationService localizationService,
        NativeWindowBoundsService windowBoundsService,
        IWindowCatalogService? windowCatalogService = null)
    {
        _owner = owner ?? throw new ArgumentNullException(nameof(owner));
        _displayMonitorService = displayMonitorService
            ?? throw new ArgumentNullException(nameof(displayMonitorService));
        _localizationService = localizationService
            ?? throw new ArgumentNullException(nameof(localizationService));
        _windowBoundsService = windowBoundsService
            ?? throw new ArgumentNullException(nameof(windowBoundsService));
        _windowCatalogService = windowCatalogService;
    }

    public bool IsPicking => _isPicking;

    public bool ConfirmCurrentPosition()
    {
        if (!_isPicking) return false;
        var point = System.Windows.Forms.Cursor.Position;
        var overlay = _activeOverlays.FirstOrDefault(window =>
            window.ContainsScreenPosition(point.X, point.Y));
        return overlay?.TryPickScreenPosition(point.X, point.Y) == true;
    }

    public Task<TargetPosition?> PickAsync(
        string prompt,
        CancellationToken cancellationToken = default,
        CoordinatePickerConstraint? constraint = null,
        bool showWindowLabel = false)
    {
        if (_isPicking)
        {
            throw new InvalidOperationException(
                _localizationService.GetString("EditorCoordinatePickerAlreadyRunning"));
        }

        cancellationToken.ThrowIfCancellationRequested();
        var monitors = _displayMonitorService.GetMonitors();

        if (monitors.Count == 0)
        {
            throw new InvalidOperationException(
                _localizationService.GetString("EditorCoordinatePickerNoMonitor"));
        }

        _isPicking = true;
        var completion = new TaskCompletionSource<TargetPosition?>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var overlays = new List<CoordinatePickerOverlayWindow>();
        _activeOverlays = overlays;
        CancellationTokenRegistration cancellationRegistration = default;

        void Complete(TargetPosition? position)
        {
            if (!completion.TrySetResult(position))
            {
                return;
            }

            cancellationRegistration.Dispose();

            foreach (var overlay in overlays)
            {
                overlay.Close();
            }

            _isPicking = false;
            _activeOverlays = [];
            _owner.Show();
            _owner.Activate();
        }

        try
        {
            _owner.Hide();

            foreach (var monitor in monitors)
            {
                var monitorText = string.Format(
                    CultureInfo.CurrentCulture,
                    _localizationService.GetString("EditorCoordinatePickerMonitorFormat"),
                    monitor.DeviceName,
                    monitor.Width,
                    monitor.Height,
                    monitor.DpiX,
                    monitor.DpiY);
                var overlay = new CoordinatePickerOverlayWindow(
                    monitor,
                    _windowBoundsService,
                    prompt,
                    monitorText,
                    constraint,
                    showWindowLabel ? GetWindowLabelAtPoint : null,
                    _localizationService.GetString("CoordinatePickerCurrentWindowFormat"),
                    _localizationService.GetString("CoordinatePickerNoWindow"),
                    _localizationService.GetString("CoordinatePickerTargetRegionFormat"),
                    _localizationService.GetString("CoordinatePickerOutsideTargetFormat"));
                overlay.PositionPicked += (_, e) => Complete(e.Position);
                overlay.PickingCancelled += (_, _) => Complete(null);
                overlays.Add(overlay);
                overlay.Show();
            }

            overlays[0].Activate();

            if (cancellationToken.CanBeCanceled)
            {
                cancellationRegistration = cancellationToken.Register(
                    () => _owner.Dispatcher.BeginInvoke(() => Complete(null)));
            }
        }
        catch
        {
            foreach (var overlay in overlays)
            {
                overlay.Close();
            }

            _isPicking = false;
            _activeOverlays = [];
            _owner.Show();
            _owner.Activate();
            throw;
        }

        return completion.Task;
    }

    private string? GetWindowLabelAtPoint(int screenX, int screenY)
    {
        var window = _windowCatalogService?.GetWindowAtScreenPoint(screenX, screenY);
        return window is null
            ? null
            : string.IsNullOrWhiteSpace(window.Title)
                ? window.ProcessName
                : $"{window.Title} · {window.ProcessName}";
    }
}
