using System.Windows;
using System.Windows.Input;
using AutoFlow.Core.Input;

namespace AutoFlow.App.Diagnostics;

public partial class InputTestWindow : Window
{
    private readonly IMouseInputService _mouseInputService;
    private readonly IKeyboardInputService _keyboardInputService;
    private readonly InputTestViewModel _viewModel;

    public InputTestWindow(
        IMouseInputService mouseInputService,
        IKeyboardInputService keyboardInputService,
        InputTestViewModel viewModel)
    {
        _mouseInputService = mouseInputService
            ?? throw new ArgumentNullException(nameof(mouseInputService));
        _keyboardInputService = keyboardInputService
            ?? throw new ArgumentNullException(nameof(keyboardInputService));
        _viewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));

        InitializeComponent();
        DataContext = viewModel;
    }

    private async void OnRunMouseTestClick(object sender, RoutedEventArgs e)
    {
        RunMouseTestButtonControl.IsEnabled = false;
        var initialClickCount = _viewModel.MouseClickCountValue;

        try
        {
            for (var seconds = 2; seconds >= 1; seconds--)
            {
                _viewModel.SetMouseCountdown(seconds);
                await Task.Delay(TimeSpan.FromSeconds(1));
            }

            var targetCenter = MouseTargetButtonControl.PointToScreen(
                new Point(
                    MouseTargetButtonControl.ActualWidth / 2,
                    MouseTargetButtonControl.ActualHeight / 2));
            _mouseInputService.MoveTo(
                new ScreenPoint(
                    Convert.ToInt32(Math.Round(targetCenter.X)),
                    Convert.ToInt32(Math.Round(targetCenter.Y))));
            await Task.Delay(250);
            _mouseInputService.Click(AutomationMouseButton.Left);
            await Task.Delay(250);

            if (_viewModel.MouseClickCountValue <= initialClickCount)
            {
                throw new InvalidOperationException(_viewModel.MouseTargetNotClickedError);
            }

            _viewModel.SetMouseCompleted();
        }
        catch (Exception exception)
        {
            _viewModel.SetMouseFailed(exception);
        }
        finally
        {
            RunMouseTestButtonControl.IsEnabled = true;
        }
    }

    private void OnMouseTargetClick(object sender, RoutedEventArgs e)
    {
        _viewModel.RecordMouseClick();
    }

    private async void OnRunKeyboardTestClick(object sender, RoutedEventArgs e)
    {
        RunKeyboardTestButtonControl.IsEnabled = false;

        try
        {
            KeyboardTargetTextBox.Clear();
            KeyboardTargetTextBox.Focus();
            Keyboard.Focus(KeyboardTargetTextBox);
            await Task.Delay(150);

            _keyboardInputService.PressChord([VirtualKey.LeftShift, VirtualKey.A]);
            _keyboardInputService.PressChord([VirtualKey.RightShift, VirtualKey.B]);
            await Task.Delay(250);

            _viewModel.SetKeyboardCompleted(KeyboardTargetTextBox.Text);
        }
        catch (Exception exception)
        {
            _viewModel.SetKeyboardFailed(exception);
        }
        finally
        {
            RunKeyboardTestButtonControl.IsEnabled = true;
        }
    }
}
