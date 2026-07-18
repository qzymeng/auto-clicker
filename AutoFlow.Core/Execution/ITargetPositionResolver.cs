using AutoFlow.Core.Automation.Models;
using AutoFlow.Core.Input;

namespace AutoFlow.Core.Execution;

public interface ITargetPositionResolver
{
    ScreenPoint Resolve(TargetPosition target);
}
