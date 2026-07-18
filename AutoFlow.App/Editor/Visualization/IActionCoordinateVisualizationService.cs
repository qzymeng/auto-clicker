using AutoFlow.Core.Automation.Models;
using AutomationMouseAction = AutoFlow.Core.Automation.Models.MouseAction;

namespace AutoFlow.App.Editor.Visualization;

public interface IActionCoordinateVisualizationService
{
    Task<bool> EditAsync(
        AutomationMouseAction action,
        AutomationPreset preset,
        CancellationToken cancellationToken = default);
}
