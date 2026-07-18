using AutoFlow.Core.Windows;

namespace AutoFlow.App.WindowTargets;

public interface IWindowTargetPickerService
{
    Task<WindowSnapshot?> PickAsync(CancellationToken cancellationToken = default);
}
