namespace AutoFlow.Core.Windows;

public sealed record WindowClientBounds(int Left, int Top, int Width, int Height);

public sealed record WindowSnapshot(
    IntPtr Handle,
    string Title,
    string ClassName,
    string ProcessName,
    string? ExecutablePath,
    WindowClientBounds ClientBounds)
{
    public WindowClientBounds? OuterBounds { get; init; }

    public int ProcessId { get; init; }
}
