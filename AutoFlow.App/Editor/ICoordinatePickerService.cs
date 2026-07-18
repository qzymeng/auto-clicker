using AutoFlow.Core.Automation.Models;

namespace AutoFlow.App.Editor;

public interface ICoordinatePickerService
{
    Task<TargetPosition?> PickAsync(
        string prompt,
        CancellationToken cancellationToken = default);
}
