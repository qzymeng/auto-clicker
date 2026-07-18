using AutoFlow.Core.Automation.Models;
using AutoFlow.Core.Execution;
using AutoFlow.Core.Input;
using AutoFlow.Windows.Execution;

namespace AutoFlow.Tests;

[TestClass]
public sealed class PlatformActionExecutorTests
{
    [TestMethod]
    public async Task MouseExecutor_WithClick_ResolvesMovesAndClicks()
    {
        var mouse = new RecordingMouseInputService();
        var resolver = new FixedTargetResolver(new ScreenPoint(500, 300));
        var executor = new MouseActionExecutor(mouse, resolver);
        var action = new MouseAction
        {
            Name = "点击",
            Operation = MouseOperation.Click,
            Button = AutomationMouseButton.Right,
            ClickCount = 2,
            Target = CreateTarget()
        };

        var result = await executor.ExecuteAsync(action, CreateContext(), CancellationToken.None);

        Assert.IsTrue(result.Succeeded);
        CollectionAssert.AreEqual(
            new[] { "Move:500,300", "Click:Right:2" },
            mouse.Calls);
    }

    [TestMethod]
    public async Task MouseExecutor_WhenDragIsCancelled_ReleasesButton()
    {
        var mouse = new RecordingMouseInputService();
        var executor = new MouseActionExecutor(
            mouse,
            new FixedTargetResolver(new ScreenPoint(100, 100)));
        var action = new MouseAction
        {
            Name = "拖拽",
            Operation = MouseOperation.Drag,
            Button = AutomationMouseButton.Left,
            DragDurationMs = 100,
            Target = CreateTarget(),
            EndTarget = CreateTarget()
        };
        var context = new AutomationExecutionContext(
            AutomationPresetValidatorTests.CreatePreset(action),
            (_, _) => throw new OperationCanceledException());

        await Assert.ThrowsExactlyAsync<OperationCanceledException>(
            () => executor.ExecuteAsync(action, context, CancellationToken.None));

        Assert.Contains("Down:Left", mouse.Calls);
        Assert.AreEqual("Up:Left", mouse.Calls[^1]);
    }

    [TestMethod]
    public async Task KeyboardExecutor_RoutesDownAndUpEvents()
    {
        var keyboard = new RecordingKeyboardInputService();
        var executor = new KeyboardActionExecutor(keyboard);
        var context = CreateContext();

        await executor.ExecuteAsync(
            new KeyboardAction
            {
                Name = "按下",
                Operation = KeyboardOperation.KeyDown,
                Key = VirtualKey.LeftControl
            },
            context,
            CancellationToken.None);
        await executor.ExecuteAsync(
            new KeyboardAction
            {
                Name = "释放",
                Operation = KeyboardOperation.KeyUp,
                Key = VirtualKey.LeftControl
            },
            context,
            CancellationToken.None);

        CollectionAssert.AreEqual(
            new[] { "Down:LeftControl", "Up:LeftControl" },
            keyboard.Calls);
    }

    [TestMethod]
    public async Task KeyboardExecutor_Cleanup_ReleasesPressedKeys()
    {
        var keyboard = new RecordingKeyboardInputService();
        var executor = new KeyboardActionExecutor(keyboard);
        var context = CreateContext();
        var action = new KeyboardAction
        {
            Name = "保持按下",
            Operation = KeyboardOperation.KeyDown,
            Key = VirtualKey.RightControl
        };

        await executor.ExecuteAsync(action, context, CancellationToken.None);
        await executor.CleanupAsync(context);

        CollectionAssert.AreEqual(
            new[] { "Down:RightControl", "Up:RightControl" },
            keyboard.Calls);
    }

    [TestMethod]
    public async Task MouseExecutor_Cleanup_ReleasesPressedButtons()
    {
        var mouse = new RecordingMouseInputService();
        var executor = new MouseActionExecutor(
            mouse,
            new FixedTargetResolver(new ScreenPoint(100, 100)));
        var context = CreateContext();
        var action = new MouseAction
        {
            Name = "保持按下",
            Operation = MouseOperation.ButtonDown,
            Button = AutomationMouseButton.Middle
        };

        await executor.ExecuteAsync(action, context, CancellationToken.None);
        await executor.CleanupAsync(context);

        CollectionAssert.AreEqual(
            new[] { "Down:Middle", "Up:Middle" },
            mouse.Calls);
    }

    [TestMethod]
    public async Task TextExecutor_ForwardsUnicodeText()
    {
        var textInput = new RecordingTextInputService();
        var executor = new TextInputActionExecutor(textInput);
        var action = new TextInputAction { Name = "文本", Text = "你好\nAutoFlow" };

        var result = await executor.ExecuteAsync(action, CreateContext(), CancellationToken.None);

        Assert.IsTrue(result.Succeeded);
        Assert.AreEqual(action.Text, textInput.Text);
    }

    private static AutomationExecutionContext CreateContext()
    {
        return new AutomationExecutionContext(
            AutomationPresetValidatorTests.CreatePreset(new DelayAction { Name = "上下文" }),
            (_, _) => Task.CompletedTask);
    }

    private static TargetPosition CreateTarget()
    {
        return new TargetPosition
        {
            MonitorDeviceName = "TEST",
            X = 10,
            Y = 10,
            RecordedWidth = 100,
            RecordedHeight = 100
        };
    }
}

internal sealed class FixedTargetResolver(ScreenPoint point) : ITargetPositionResolver
{
    public ScreenPoint Resolve(TargetPosition target) => point;
}

internal sealed class RecordingMouseInputService : IMouseInputService
{
    public List<string> Calls { get; } = [];

    public void MoveTo(ScreenPoint point) => Calls.Add($"Move:{point.X},{point.Y}");

    public void ButtonDown(AutomationMouseButton button) => Calls.Add($"Down:{button}");

    public void ButtonUp(AutomationMouseButton button) => Calls.Add($"Up:{button}");

    public void Click(AutomationMouseButton button, int count = 1) => Calls.Add($"Click:{button}:{count}");

    public void ScrollVertical(int delta) => Calls.Add($"Wheel:{delta}");
}

internal sealed class RecordingKeyboardInputService : IKeyboardInputService
{
    public List<string> Calls { get; } = [];

    public void KeyDown(VirtualKey key) => Calls.Add($"Down:{key}");

    public void KeyUp(VirtualKey key) => Calls.Add($"Up:{key}");

    public void PressKey(VirtualKey key) => Calls.Add($"Press:{key}");

    public void PressChord(IReadOnlyList<VirtualKey> keys) => Calls.Add($"Chord:{string.Join('+', keys)}");
}

internal sealed class RecordingTextInputService : ITextInputService
{
    public string? Text { get; private set; }

    public void InputText(string text) => Text = text;
}
