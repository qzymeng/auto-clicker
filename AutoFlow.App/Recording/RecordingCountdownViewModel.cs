using AutoFlow.App.ViewModels;

namespace AutoFlow.App.Recording;

public sealed class RecordingCountdownViewModel : ObservableObject
{
    private int _remainingSeconds;

    public RecordingCountdownViewModel(
        int seconds,
        string heading,
        string description,
        string cancelButtonText)
    {
        if (seconds <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(seconds));
        }

        _remainingSeconds = seconds;
        Heading = heading ?? throw new ArgumentNullException(nameof(heading));
        Description = description ?? throw new ArgumentNullException(nameof(description));
        CancelButtonText = cancelButtonText ?? throw new ArgumentNullException(nameof(cancelButtonText));
    }

    public string Heading { get; }

    public string Description { get; }

    public string CancelButtonText { get; }

    public int RemainingSeconds
    {
        get => _remainingSeconds;
        private set => SetProperty(ref _remainingSeconds, value);
    }

    public bool IsCompleted { get; private set; }

    public bool IsCancelled { get; private set; }

    public bool Advance()
    {
        if (IsCancelled || IsCompleted)
        {
            return IsCompleted;
        }

        RemainingSeconds--;
        IsCompleted = RemainingSeconds == 0;
        return IsCompleted;
    }

    public void Cancel()
    {
        if (!IsCompleted)
        {
            IsCancelled = true;
        }
    }
}
