using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using AutoFlow.Core.Input;

namespace AutoFlow.App.Editor;

public sealed class KeyCaptureTextBox : TextBox
{
    public static readonly DependencyProperty SelectedKeyProperty = DependencyProperty.Register(
        nameof(SelectedKey),
        typeof(VirtualKey),
        typeof(KeyCaptureTextBox),
        new FrameworkPropertyMetadata(
            VirtualKey.A,
            FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
            OnSelectedKeyChanged));

    public static readonly DependencyProperty CapturePromptProperty = DependencyProperty.Register(
        nameof(CapturePrompt),
        typeof(string),
        typeof(KeyCaptureTextBox),
        new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty UnsupportedKeyMessageProperty =
        DependencyProperty.Register(
            nameof(UnsupportedKeyMessage),
            typeof(string),
            typeof(KeyCaptureTextBox),
            new PropertyMetadata(string.Empty));

    public KeyCaptureTextBox()
    {
        IsReadOnly = true;
        IsReadOnlyCaretVisible = false;
        Focusable = true;
        Cursor = Cursors.Hand;
        UpdateDisplayText();
    }

    public VirtualKey SelectedKey
    {
        get => (VirtualKey)GetValue(SelectedKeyProperty);
        set => SetValue(SelectedKeyProperty, value);
    }

    public string CapturePrompt
    {
        get => (string)GetValue(CapturePromptProperty);
        set => SetValue(CapturePromptProperty, value);
    }

    public string UnsupportedKeyMessage
    {
        get => (string)GetValue(UnsupportedKeyMessageProperty);
        set => SetValue(UnsupportedKeyMessageProperty, value);
    }

    protected override void OnGotKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnGotKeyboardFocus(e);
        Text = CapturePrompt;
        SelectAll();
    }

    protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnLostKeyboardFocus(e);
        UpdateDisplayText();
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        var key = e.Key switch
        {
            Key.System => e.SystemKey,
            Key.ImeProcessed => e.ImeProcessedKey,
            Key.DeadCharProcessed => e.DeadCharProcessedKey,
            _ => e.Key
        };

        if (WpfVirtualKeyMapper.TryMap(key, out var mappedKey))
        {
            SetCurrentValue(SelectedKeyProperty, mappedKey);
            UpdateDisplayText();
            ToolTip = null;
        }
        else
        {
            Text = UnsupportedKeyMessage;
            ToolTip = UnsupportedKeyMessage;
        }

        SelectAll();
        e.Handled = true;
    }

    protected override void OnPreviewTextInput(TextCompositionEventArgs e)
    {
        e.Handled = true;
    }

    private static void OnSelectedKeyChanged(
        DependencyObject dependencyObject,
        DependencyPropertyChangedEventArgs e)
    {
        ((KeyCaptureTextBox)dependencyObject).UpdateDisplayText();
    }

    private void UpdateDisplayText()
    {
        Text = SelectedKey.ToString();
    }
}
