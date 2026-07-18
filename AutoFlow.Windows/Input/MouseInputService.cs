using AutoFlow.Core.Input;
using AutoFlow.Windows.Displays;
using AutoFlow.Windows.Native;

namespace AutoFlow.Windows.Input;

public sealed class MouseInputService : IMouseInputService
{
    private const uint XButton1Data = 0x0001;
    private const uint XButton2Data = 0x0002;
    private readonly INativeInputSender _sender;
    private readonly IVirtualScreenProvider _virtualScreenProvider;

    public MouseInputService()
        : this(new SendInputNativeSender(), new Win32VirtualScreenProvider())
    {
    }

    internal MouseInputService(
        INativeInputSender sender,
        IVirtualScreenProvider virtualScreenProvider)
    {
        _sender = sender ?? throw new ArgumentNullException(nameof(sender));
        _virtualScreenProvider = virtualScreenProvider
            ?? throw new ArgumentNullException(nameof(virtualScreenProvider));
    }

    public void MoveTo(ScreenPoint point)
    {
        var normalizedPoint = AbsoluteCoordinateMapper.Normalize(
            point,
            _virtualScreenProvider.GetBounds());
        var input = NativeInputFactory.CreateMouse(
            MouseInputFlags.Move | MouseInputFlags.Absolute | MouseInputFlags.VirtualDesk,
            normalizedPoint.X,
            normalizedPoint.Y);

        _sender.Send([input]);
    }

    public void ButtonDown(AutomationMouseButton button)
    {
        var mapping = GetButtonMapping(button);
        _sender.Send([NativeInputFactory.CreateMouse(mapping.DownFlag, mouseData: mapping.MouseData)]);
    }

    public void ButtonUp(AutomationMouseButton button)
    {
        var mapping = GetButtonMapping(button);
        _sender.Send([NativeInputFactory.CreateMouse(mapping.UpFlag, mouseData: mapping.MouseData)]);
    }

    public void Click(AutomationMouseButton button, int count = 1)
    {
        if (count is < 1 or > 100)
        {
            throw new ArgumentOutOfRangeException(nameof(count), count, "单次调用的点击次数必须在 1 到 100 之间。");
        }

        var mapping = GetButtonMapping(button);
        var inputs = new NativeInput[count * 2];

        for (var index = 0; index < count; index++)
        {
            inputs[index * 2] = NativeInputFactory.CreateMouse(
                mapping.DownFlag,
                mouseData: mapping.MouseData);
            inputs[(index * 2) + 1] = NativeInputFactory.CreateMouse(
                mapping.UpFlag,
                mouseData: mapping.MouseData);
        }

        _sender.Send(inputs);
    }

    public void ScrollVertical(int delta)
    {
        if (delta == 0)
        {
            throw new ArgumentOutOfRangeException(nameof(delta), "滚轮增量不能为 0。");
        }

        _sender.Send(
        [
            NativeInputFactory.CreateMouse(
                MouseInputFlags.Wheel,
                mouseData: unchecked((uint)delta))
        ]);
    }

    private static MouseButtonMapping GetButtonMapping(AutomationMouseButton button)
    {
        return button switch
        {
            AutomationMouseButton.Left => new MouseButtonMapping(
                MouseInputFlags.LeftDown,
                MouseInputFlags.LeftUp,
                0),
            AutomationMouseButton.Right => new MouseButtonMapping(
                MouseInputFlags.RightDown,
                MouseInputFlags.RightUp,
                0),
            AutomationMouseButton.Middle => new MouseButtonMapping(
                MouseInputFlags.MiddleDown,
                MouseInputFlags.MiddleUp,
                0),
            AutomationMouseButton.XButton1 => new MouseButtonMapping(
                MouseInputFlags.XDown,
                MouseInputFlags.XUp,
                XButton1Data),
            AutomationMouseButton.XButton2 => new MouseButtonMapping(
                MouseInputFlags.XDown,
                MouseInputFlags.XUp,
                XButton2Data),
            _ => throw new ArgumentOutOfRangeException(nameof(button), button, "不支持的鼠标按钮。")
        };
    }

    private readonly record struct MouseButtonMapping(
        MouseInputFlags DownFlag,
        MouseInputFlags UpFlag,
        uint MouseData);
}
