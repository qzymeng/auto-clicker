namespace AutoFlow.Core.Windows;

public interface IWindowCatalogService
{
    IReadOnlyList<WindowSnapshot> GetVisibleWindows();

    WindowSnapshot? GetWindowAtScreenPoint(int screenX, int screenY);
}
