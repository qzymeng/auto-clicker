using System.Windows;
using AutoFlow.App.Editor;
using AutoFlow.Core.Displays;
using AutoFlow.Core.Localization;
using AutoFlow.Core.Windows;

namespace AutoFlow.App.WindowTargets;

public sealed class WpfWindowTargetPickerService(
    Window owner,
    IWindowCatalogService windowCatalogService,
    IDisplayMonitorService displayMonitorService,
    ICoordinatePickerService coordinatePickerService,
    ILocalizationService localizationService) : IWindowTargetPickerService
{
    public async Task<WindowSnapshot?> PickAsync(
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var dialog = new WindowTargetPickerDialog(
            owner,
            windowCatalogService,
            localizationService);
        var accepted = dialog.ShowDialog() == true;

        if (accepted)
        {
            return dialog.SelectedWindow;
        }

        if (!dialog.PickFromScreen)
        {
            return null;
        }

        var position = await coordinatePickerService.PickAsync(
            localizationService.GetString("WindowPickerScreenPrompt"),
            cancellationToken,
            showWindowLabel: true);
        if (position is null)
        {
            return null;
        }

        var monitor = displayMonitorService.GetMonitors().FirstOrDefault(candidate =>
            string.Equals(
                candidate.DeviceName,
                position.MonitorDeviceName,
                StringComparison.OrdinalIgnoreCase));
        if (monitor is null)
        {
            throw new InvalidOperationException(
                localizationService.GetString("WindowPickerMonitorMissing"));
        }

        owner.Hide();
        try
        {
            await owner.Dispatcher.InvokeAsync(
                () => { },
                System.Windows.Threading.DispatcherPriority.ApplicationIdle,
                cancellationToken);
            return windowCatalogService.GetWindowAtScreenPoint(
                checked(monitor.Left + position.X),
                checked(monitor.Top + position.Y));
        }
        finally
        {
            owner.Show();
            owner.Activate();
        }
    }
}
