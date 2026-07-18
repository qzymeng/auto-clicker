using AutoFlow.Windows.Native;

namespace AutoFlow.Windows.Displays;

internal sealed class Win32VirtualScreenProvider : IVirtualScreenProvider
{
    private const int SmXVirtualScreen = 76;
    private const int SmYVirtualScreen = 77;
    private const int SmCxVirtualScreen = 78;
    private const int SmCyVirtualScreen = 79;

    public VirtualScreenBounds GetBounds()
    {
        return new VirtualScreenBounds(
            NativeMethods.GetSystemMetrics(SmXVirtualScreen),
            NativeMethods.GetSystemMetrics(SmYVirtualScreen),
            NativeMethods.GetSystemMetrics(SmCxVirtualScreen),
            NativeMethods.GetSystemMetrics(SmCyVirtualScreen));
    }
}
