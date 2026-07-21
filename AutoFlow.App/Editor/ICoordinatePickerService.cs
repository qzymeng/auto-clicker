using AutoFlow.Core.Automation.Models;

namespace AutoFlow.App.Editor;

public sealed record CoordinatePickerConstraint(
    int Left,
    int Top,
    int Width,
    int Height,
    string Label)
{
    public bool Contains(int screenX, int screenY) =>
        screenX >= Left && screenX < Left + Width &&
        screenY >= Top && screenY < Top + Height;
}

public interface ICoordinatePickerService
{
    bool IsPicking => false;

    Task<TargetPosition?> PickAsync(
        string prompt,
        CancellationToken cancellationToken = default,
        CoordinatePickerConstraint? constraint = null,
        bool showWindowLabel = false);

    bool ConfirmCurrentPosition() => false;
}
