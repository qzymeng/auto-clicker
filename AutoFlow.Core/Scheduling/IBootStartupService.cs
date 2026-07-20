namespace AutoFlow.Core.Scheduling;

public interface IBootStartupService
{
    bool IsRegistered();

    void Register();

    void Unregister();
}
