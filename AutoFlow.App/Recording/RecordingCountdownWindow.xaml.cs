using System.ComponentModel;
using System.Windows;
using System.Windows.Threading;

namespace AutoFlow.App.Recording;

public partial class RecordingCountdownWindow : Window
{
    private readonly DispatcherTimer _timer;
    private readonly RecordingCountdownViewModel _viewModel;

    public RecordingCountdownWindow(Window? owner, RecordingCountdownViewModel viewModel)
    {
        if (owner is not null)
        {
            Owner = owner;
        }

        _viewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
        InitializeComponent();
        DataContext = viewModel;
        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _timer.Tick += OnTimerTick;
    }

    private void OnContentRendered(object? sender, EventArgs e) => _timer.Start();

    private void OnTimerTick(object? sender, EventArgs e)
    {
        if (!_viewModel.Advance())
        {
            return;
        }

        _timer.Stop();
        DialogResult = true;
    }

    private void OnCancelClick(object sender, RoutedEventArgs e)
    {
        _viewModel.Cancel();
        DialogResult = false;
    }

    private void OnClosing(object? sender, CancelEventArgs e)
    {
        _timer.Stop();
        _timer.Tick -= OnTimerTick;
        if (!_viewModel.IsCompleted)
        {
            _viewModel.Cancel();
        }
    }
}
