using System.Diagnostics;
using System.Windows.Controls;
using System.Windows.Navigation;

namespace AutoFlow.App.Settings;

using System.Windows;
using System.Windows.Input;
using AutoFlow.Core.HotKeys;
using AutoFlow.Core.Input;
using AutoFlow.Windows.HotKeys;

public partial class SettingsPageView : UserControl
{
    private GlobalHotKeyCaptureService? _captureService;
    private HotKeySettingItemViewModel? _captureTarget;

    public SettingsPageView()
    {
        InitializeComponent();
        Unloaded += (_, _) => StopCapture();
    }

    private void OnHotKeyPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (sender is not TextBox { DataContext: HotKeySettingItemViewModel item }) return;
        e.Handled = true;
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (key == Key.Escape) return;
        if (key is Key.Back or Key.Delete)
        {
            item.Clear();
            return;
        }

        if (key is Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt or
            Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin)
        {
            return;
        }

        var modifiers = HotKeyModifiers.None;
        if (Keyboard.Modifiers.HasFlag(ModifierKeys.Control)) modifiers |= HotKeyModifiers.Control;
        if (Keyboard.Modifiers.HasFlag(ModifierKeys.Alt)) modifiers |= HotKeyModifiers.Alt;
        if (Keyboard.Modifiers.HasFlag(ModifierKeys.Shift)) modifiers |= HotKeyModifiers.Shift;
        if (Keyboard.Modifiers.HasFlag(ModifierKeys.Windows)) modifiers |= HotKeyModifiers.Windows;
        var virtualKey = (VirtualKey)KeyInterop.VirtualKeyFromKey(key);
        item.Capture(modifiers, virtualKey);
    }

    private void OnHotKeyCaptureFocusChanged(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (DataContext is not SettingsPageViewModel viewModel ||
            sender is not TextBox { DataContext: HotKeySettingItemViewModel item })
        {
            return;
        }

        var isActive = e.NewFocus == sender;
        viewModel.SetHotKeyCaptureActive(isActive);
        if (isActive)
        {
            StopCapture();
            _captureTarget = item;
            _captureService = new GlobalHotKeyCaptureService();
            _captureService.GestureCaptured += OnGestureCaptured;
            try
            {
                _captureService.Start();
            }
            catch
            {
                StopCapture();
            }
        }
        else if (ReferenceEquals(_captureTarget, item))
        {
            StopCapture();
        }
    }

    private void OnGestureCaptured(object? sender, HotKeyGestureEventArgs e)
    {
        var target = _captureTarget;
        if (target is null) return;
        _ = Dispatcher.BeginInvoke(() => target.Capture(e.Modifiers, e.Key));
    }

    private void StopCapture()
    {
        if (_captureService is not null)
        {
            _captureService.GestureCaptured -= OnGestureCaptured;
            _captureService.Dispose();
            _captureService = null;
        }

        _captureTarget = null;
    }

    private void OnClearHotKeyClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: HotKeySettingItemViewModel item }) item.Clear();
    }

    private void OnHyperlinkNavigate(object sender, RequestNavigateEventArgs e)
    {
        Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true });
        e.Handled = true;
    }
}
