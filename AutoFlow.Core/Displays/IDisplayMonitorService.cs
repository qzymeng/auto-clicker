namespace AutoFlow.Core.Displays;

public interface IDisplayMonitorService
{
    IReadOnlyList<DisplayMonitorSnapshot> GetMonitors();
}
