namespace AutoFlow.Core.Automation.Models;

public enum ActionType
{
    MouseMove,
    MouseClick,
    MouseButtonDown,
    MouseButtonUp,
    MouseDrag,
    MouseWheel,
    KeyboardKeyDown,
    KeyboardKeyUp,
    TextInput,
    Delay,
    ActionGroup
}

public enum ActionSource
{
    Manual,
    Recording,
    Imported
}

public enum MouseOperation
{
    Move,
    Click,
    ButtonDown,
    ButtonUp,
    Drag,
    Wheel
}

public enum KeyboardOperation
{
    KeyDown,
    KeyUp
}

public enum WaitMode
{
    None,
    Fixed,
    Random
}

public enum LoopMode
{
    Once,
    FixedCount,
    Infinite,
    Duration
}

public enum FailureMode
{
    StopTask,
    SkipAction,
    Retry
}

public enum RetryFailureBehavior
{
    StopTask,
    SkipAction
}

public enum TargetMode
{
    GlobalScreen,
    WindowPresent,
    WindowBound
}

public enum WindowTitleMatchMode
{
    Ignore,
    Exact,
    Contains
}

public enum CoordinateSpace
{
    Monitor,
    WindowClient
}
