namespace AutoFlow.App;

internal sealed class WindowCloseCoordinator
{
    private readonly Action<Action> _scheduleClose;

    public WindowCloseCoordinator(Action<Action> scheduleClose)
    {
        _scheduleClose = scheduleClose ?? throw new ArgumentNullException(nameof(scheduleClose));
    }

    public bool CanCloseImmediately { get; private set; }

    public bool IsChecking { get; private set; }

    public async Task RequestCloseAsync(
        Func<Task<bool>> canClose,
        Action close)
    {
        ArgumentNullException.ThrowIfNull(canClose);
        ArgumentNullException.ThrowIfNull(close);

        if (CanCloseImmediately || IsChecking)
        {
            return;
        }

        IsChecking = true;

        try
        {
            if (!await canClose())
            {
                return;
            }

            CanCloseImmediately = true;
            _scheduleClose(close);
        }
        finally
        {
            IsChecking = false;
        }
    }
}
