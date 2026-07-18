namespace AutoFlow.Core.Configuration;

public interface IConfigurationService
{
    string ConfigurationPath { get; }

    Task<ConfigurationLoadResult> LoadAsync(CancellationToken cancellationToken = default);

    Task SaveAsync(AppConfiguration configuration, CancellationToken cancellationToken = default);
}
