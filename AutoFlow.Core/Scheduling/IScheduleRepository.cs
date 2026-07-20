namespace AutoFlow.Core.Scheduling;

public interface IScheduleRepository
{
    Task<IReadOnlyList<ScheduleConfiguration>> ListAsync(CancellationToken cancellationToken = default);

    Task<ScheduleConfiguration?> GetAsync(Guid id, CancellationToken cancellationToken = default);

    Task SaveAsync(ScheduleConfiguration schedule, CancellationToken cancellationToken = default);

    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
