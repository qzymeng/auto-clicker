namespace AutoFlow.Core.Input;

public interface IMouseInputService
{
    void MoveTo(ScreenPoint point);

    void ButtonDown(AutomationMouseButton button);

    void ButtonUp(AutomationMouseButton button);

    void Click(AutomationMouseButton button, int count = 1);

    void ScrollVertical(int delta);
}
