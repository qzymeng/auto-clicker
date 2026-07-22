using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Nodes;
using AutoFlow.Core.Configuration;
using AutoFlow.Core.HotKeys;
using AutoFlow.Storage.Paths;

namespace AutoFlow.Storage.Configuration;

public sealed class JsonConfigurationService : IConfigurationService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        AllowTrailingCommas = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly TimeProvider _timeProvider;

    public JsonConfigurationService(string configurationPath, TimeProvider? timeProvider = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(configurationPath);

        ConfigurationPath = Path.GetFullPath(configurationPath);
        _timeProvider = timeProvider ?? TimeProvider.System;

        var directory = Path.GetDirectoryName(ConfigurationPath)
            ?? throw new ArgumentException("配置文件路径必须包含目录。", nameof(configurationPath));
        Directory.CreateDirectory(directory);
    }

    public string ConfigurationPath { get; }

    public static JsonConfigurationService CreateDefault(TimeProvider? timeProvider = null)
    {
        var portableDirectory = Path.Combine(AppContext.BaseDirectory, "Config");

        try
        {
            EnsureDirectoryIsWritable(portableDirectory);
            return new JsonConfigurationService(
                Path.Combine(portableDirectory, "appsettings.json"),
                timeProvider);
        }
        catch (Exception exception) when (exception is UnauthorizedAccessException or IOException)
        {
            var localDirectory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "AutoFlow",
                "Config");
            EnsureDirectoryIsWritable(localDirectory);
            return new JsonConfigurationService(
                Path.Combine(localDirectory, "appsettings.json"),
                timeProvider);
        }
    }

    public static JsonConfigurationService Create(
        ApplicationDataPaths paths,
        TimeProvider? timeProvider = null)
    {
        ArgumentNullException.ThrowIfNull(paths);
        return new JsonConfigurationService(
            Path.Combine(paths.ConfigDirectory, "appsettings.json"),
            timeProvider);
    }

    public async Task<ConfigurationLoadResult> LoadAsync(CancellationToken cancellationToken = default)
    {
        if (!File.Exists(ConfigurationPath))
        {
            var defaultConfiguration = new AppConfiguration();
            await SaveAsync(defaultConfiguration, cancellationToken).ConfigureAwait(false);
            return new ConfigurationLoadResult(defaultConfiguration, CreatedDefault: true, InvalidBackupPath: null);
        }

        try
        {
            var json = await File.ReadAllTextAsync(ConfigurationPath, cancellationToken)
                .ConfigureAwait(false);
            var root = JsonNode.Parse(
                json,
                documentOptions: new JsonDocumentOptions
                {
                    AllowTrailingCommas = true,
                    CommentHandling = JsonCommentHandling.Skip
                })?.AsObject()
                ?? throw new InvalidDataException("配置文件内容为空。");
            var foundSchema = root["schemaVersion"]?.GetValue<int>() ?? 1;
            if (foundSchema > ConfigurationSchema.CurrentVersion)
            {
                throw new UnsupportedDataSchemaException(
                    "应用配置",
                    foundSchema,
                    ConfigurationSchema.CurrentVersion);
            }

            var requiresMigration = foundSchema < ConfigurationSchema.CurrentVersion;
            root["schemaVersion"] = ConfigurationSchema.CurrentVersion;
            var configuration = root.Deserialize<AppConfiguration>(JsonOptions);

            Validate(configuration);
            if (requiresMigration)
            {
                await SaveAsync(configuration!, cancellationToken).ConfigureAwait(false);
            }

            return new ConfigurationLoadResult(configuration!, CreatedDefault: false, InvalidBackupPath: null);
        }
        catch (Exception exception) when (exception is JsonException or InvalidDataException)
        {
            var backupPath = CreateInvalidBackup();
            var defaultConfiguration = new AppConfiguration();
            await SaveAsync(defaultConfiguration, cancellationToken).ConfigureAwait(false);
            return new ConfigurationLoadResult(defaultConfiguration, CreatedDefault: true, backupPath);
        }
    }

    public async Task SaveAsync(
        AppConfiguration configuration,
        CancellationToken cancellationToken = default)
    {
        Validate(configuration);

        var temporaryPath = $"{ConfigurationPath}.{Guid.NewGuid():N}.tmp";

        try
        {
            await using (var stream = new FileStream(
                temporaryPath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                bufferSize: 4096,
                FileOptions.Asynchronous | FileOptions.WriteThrough))
            {
                await JsonSerializer.SerializeAsync(
                    stream,
                    configuration,
                    JsonOptions,
                    cancellationToken).ConfigureAwait(false);
                await stream.FlushAsync(cancellationToken).ConfigureAwait(false);
            }

            File.Move(temporaryPath, ConfigurationPath, overwrite: true);
        }
        catch
        {
            if (File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }

            throw;
        }
    }

    private static void Validate(AppConfiguration? configuration)
    {
        if (configuration is null)
        {
            throw new InvalidDataException("配置文件内容为空。");
        }

        if (configuration.SchemaVersion != ConfigurationSchema.CurrentVersion)
        {
            throw new InvalidDataException(
                $"schemaVersion 必须为 {ConfigurationSchema.CurrentVersion}。");
        }

        if (string.IsNullOrWhiteSpace(configuration.Language))
        {
            throw new InvalidDataException("language 不能为空。");
        }

        try
        {
            _ = CultureInfo.GetCultureInfo(configuration.Language);
        }
        catch (CultureNotFoundException exception)
        {
            throw new InvalidDataException("language 不是有效的区域名称。", exception);
        }

        if (!Enum.IsDefined(configuration.CloseBehavior))
        {
            throw new InvalidDataException("closeBehavior 不是支持的值。");
        }

        if (configuration.Recording is null)
        {
            throw new InvalidDataException("recording 配置不能为空。");
        }

        if (configuration.Recording.CountdownSeconds is < 0 or > 10)
        {
            throw new InvalidDataException("recording.countdownSeconds 必须在 0 到 10 之间。");
        }

        if (!Enum.IsDefined(configuration.Recording.DefaultMode))
        {
            throw new InvalidDataException("recording.defaultMode 不是支持的值。");
        }

        if (!Enum.IsDefined(configuration.Recording.DefaultPrecision))
        {
            throw new InvalidDataException("recording.defaultPrecision 不是支持的值。");
        }

        if (configuration.Logs is null)
        {
            throw new InvalidDataException("logs 配置不能为空。");
        }

        if (configuration.Logs.RetentionDays is < 1 or > 3650)
        {
            throw new InvalidDataException("logs.retentionDays 必须在 1 到 3650 之间。");
        }

        if (configuration.Logs.MaximumFailureScreenshotsPerPreset is < 1 or > 10000)
        {
            throw new InvalidDataException(
                "logs.maximumFailureScreenshotsPerPreset 必须在 1 到 10000 之间。");
        }

        if (configuration.HotKeys is null)
        {
            throw new InvalidDataException("hotKeys 配置不能为空。");
        }

        var hotKeyValidation = new HotKeyBindingValidator().Validate(configuration.HotKeys.Bindings);
        if (!hotKeyValidation.IsValid)
        {
            throw new InvalidDataException(hotKeyValidation.Issues[0].Message);
        }
    }

    private static void EnsureDirectoryIsWritable(string directory)
    {
        Directory.CreateDirectory(directory);
        var probePath = Path.Combine(directory, $".autoflow-write-test-{Guid.NewGuid():N}.tmp");

        using (File.Create(probePath))
        {
        }

        File.Delete(probePath);
    }

    private string CreateInvalidBackup()
    {
        var directory = Path.GetDirectoryName(ConfigurationPath)!;
        var backupPath = Path.Combine(
            directory,
            $"appsettings.invalid-{_timeProvider.GetUtcNow():yyyyMMdd-HHmmss-fff}-{Guid.NewGuid():N}.json");
        File.Copy(ConfigurationPath, backupPath, overwrite: false);
        return backupPath;
    }
}
