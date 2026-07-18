using AutoFlow.Core.Input;

namespace AutoFlow.Core.Recording;

public enum RawInputEventKind
{
    MouseMove,
    MouseButtonDown,
    MouseButtonUp,
    MouseWheel,
    KeyDown,
    KeyUp
}

public sealed record RawInputEvent
{
    private RawInputEvent(
        long timestampMilliseconds,
        RawInputEventKind kind,
        int screenX,
        int screenY,
        AutomationMouseButton? mouseButton,
        int wheelDelta,
        VirtualKey? key,
        bool isInjected,
        bool isAutoFlowInjected,
        bool isStopShortcutEvent)
    {
        TimestampMilliseconds = timestampMilliseconds;
        Kind = kind;
        ScreenX = screenX;
        ScreenY = screenY;
        MouseButton = mouseButton;
        WheelDelta = wheelDelta;
        Key = key;
        IsInjected = isInjected;
        IsAutoFlowInjected = isAutoFlowInjected;
        IsStopShortcutEvent = isStopShortcutEvent;
    }

    public long TimestampMilliseconds { get; }

    public RawInputEventKind Kind { get; }

    public int ScreenX { get; }

    public int ScreenY { get; }

    public AutomationMouseButton? MouseButton { get; }

    public int WheelDelta { get; }

    public VirtualKey? Key { get; }

    public bool IsInjected { get; }

    public bool IsAutoFlowInjected { get; }

    public bool IsStopShortcutEvent { get; }

    public static RawInputEvent MouseMove(
        long timestampMilliseconds,
        int screenX,
        int screenY,
        bool isInjected = false,
        bool isAutoFlowInjected = false) => new(
            timestampMilliseconds,
            RawInputEventKind.MouseMove,
            screenX,
            screenY,
            null,
            0,
            null,
            isInjected,
            isAutoFlowInjected,
            false);

    public static RawInputEvent MouseButtonDown(
        long timestampMilliseconds,
        int screenX,
        int screenY,
        AutomationMouseButton button,
        bool isInjected = false,
        bool isAutoFlowInjected = false) => MouseButtonEvent(
            timestampMilliseconds,
            RawInputEventKind.MouseButtonDown,
            screenX,
            screenY,
            button,
            isInjected,
            isAutoFlowInjected);

    public static RawInputEvent MouseButtonUp(
        long timestampMilliseconds,
        int screenX,
        int screenY,
        AutomationMouseButton button,
        bool isInjected = false,
        bool isAutoFlowInjected = false) => MouseButtonEvent(
            timestampMilliseconds,
            RawInputEventKind.MouseButtonUp,
            screenX,
            screenY,
            button,
            isInjected,
            isAutoFlowInjected);

    public static RawInputEvent MouseWheel(
        long timestampMilliseconds,
        int screenX,
        int screenY,
        int wheelDelta,
        bool isInjected = false,
        bool isAutoFlowInjected = false) => new(
            timestampMilliseconds,
            RawInputEventKind.MouseWheel,
            screenX,
            screenY,
            null,
            wheelDelta,
            null,
            isInjected,
            isAutoFlowInjected,
            false);

    public static RawInputEvent KeyDown(
        long timestampMilliseconds,
        VirtualKey key,
        bool isInjected = false,
        bool isAutoFlowInjected = false,
        bool isStopShortcutEvent = false) => KeyEvent(
            timestampMilliseconds,
            RawInputEventKind.KeyDown,
            key,
            isInjected,
            isAutoFlowInjected,
            isStopShortcutEvent);

    public static RawInputEvent KeyUp(
        long timestampMilliseconds,
        VirtualKey key,
        bool isInjected = false,
        bool isAutoFlowInjected = false,
        bool isStopShortcutEvent = false) => KeyEvent(
            timestampMilliseconds,
            RawInputEventKind.KeyUp,
            key,
            isInjected,
            isAutoFlowInjected,
            isStopShortcutEvent);

    private static RawInputEvent MouseButtonEvent(
        long timestampMilliseconds,
        RawInputEventKind kind,
        int screenX,
        int screenY,
        AutomationMouseButton button,
        bool isInjected,
        bool isAutoFlowInjected) => new(
            timestampMilliseconds,
            kind,
            screenX,
            screenY,
            button,
            0,
            null,
            isInjected,
            isAutoFlowInjected,
            false);

    private static RawInputEvent KeyEvent(
        long timestampMilliseconds,
        RawInputEventKind kind,
        VirtualKey key,
        bool isInjected,
        bool isAutoFlowInjected,
        bool isStopShortcutEvent) => new(
            timestampMilliseconds,
            kind,
            0,
            0,
            null,
            0,
            key,
            isInjected,
            isAutoFlowInjected,
            isStopShortcutEvent);
}
