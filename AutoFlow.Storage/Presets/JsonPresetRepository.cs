using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using AutoFlow.Core.Automation.Models;
using AutoFlow.Core.Automation.Presets;
using AutoFlow.Core.Automation.Validation;
using AutoFlow.Storage.Paths;

namespace AutoFlow.Storage.Presets;

public sealed class JsonPresetRepository : IPresetRepository
{
    private static readonly JsonSerializerOptions JsonOptions = CreateJsonOptions();
    private static readonly JsonDocumentOptions DocumentOptions = new()
    {
        AllowTrailingCommas = true,
        CommentHandling = JsonCommentHandling.Skip
    };

    private readonly string _applicationVersion;
    private readonly PresetMigrationPipeline _migrationPipeline;
    private readonly TimeProvider _timeProvider;
    private readonly AutomationPresetValidator _validator = new();

    public JsonPresetRepository(
        string presetsDirectory,
        string applicationVersion,
        TimeProvider? timeProvider = null,
        IEnumerable<IPresetMigration>? migrations = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(presetsDirectory);
        ArgumentException.ThrowIfNullOrWhiteSpace(applicationVersion);

        PresetsDirectory = Path.GetFullPath(presetsDirectory);
        _applicationVersion = applicationVersion;
        _timeProvider = timeProvider ?? TimeProvider.System;
        _migrationPipeline = new PresetMigrationPipeline(CreateMigrations(migrations));
        Directory.CreateDirectory(PresetsDirectory);
    }

    public string PresetsDirectory { get; }

    public static JsonPresetRepository CreateDefault(
        string applicationVersion,
        TimeProvider? timeProvider = null,
        IEnumerable<IPresetMigration>? migrations = null)
    {
        var portableDirectory = Path.Combine(AppContext.BaseDirectory, "Presets");

        try
        {
            EnsureDirectoryIsWritable(portableDirectory);
            return new JsonPresetRepository(
                portableDirectory,
                applicationVersion,
                timeProvider,
                migrations);
        }
        catch (Exception exception) when (exception is UnauthorizedAccessException or IOException)
        {
            var localDirectory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "AutoFlow",
                "Presets");
            EnsureDirectoryIsWritable(localDirectory);
            return new JsonPresetRepository(
                localDirectory,
                applicationVersion,
                timeProvider,
                migrations);
        }
    }

    public static JsonPresetRepository Create(
        ApplicationDataPaths paths,
        string applicationVersion,
        TimeProvider? timeProvider = null,
        IEnumerable<IPresetMigration>? migrations = null)
    {
        ArgumentNullException.ThrowIfNull(paths);
        return new JsonPresetRepository(
            paths.PresetsDirectory,
            applicationVersion,
            timeProvider,
            migrations);
    }

    public string GetPresetPath(Guid presetId)
    {
        if (presetId == Guid.Empty)
        {
            throw new ArgumentException("预设 ID 不能为空。", nameof(presetId));
        }

        return Path.Combine(PresetsDirectory, $"{presetId:N}.autoflow");
    }

    public async Task<PresetCatalogResult> ListAsync(
        CancellationToken cancellationToken = default)
    {
        var summaries = new List<PresetSummary>();
        var issues = new List<PresetCatalogIssue>();

        foreach (var path in Directory.EnumerateFiles(PresetsDirectory, "*.autoflow"))
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                var preset = await ReadFileAsync(
                    path,
                    persistMigration: true,
                    cancellationToken).ConfigureAwait(false);
                summaries.Add(new PresetSummary(
                    preset.Id,
                    preset.Name,
                    preset.Description,
                    preset.Category,
                    preset.CreatedAtUtc,
                    preset.UpdatedAtUtc));
            }
            catch (Exception exception) when (
                exception is PresetFileException or IOException or UnauthorizedAccessException)
            {
                issues.Add(new PresetCatalogIssue(path, exception.Message));
            }
        }

        return new PresetCatalogResult(
            summaries.OrderBy(summary => summary.Name, StringComparer.CurrentCulture).ToArray(),
            issues);
    }

    public Task<AutomationPreset> LoadAsync(
        Guid presetId,
        CancellationToken cancellationToken = default)
    {
        var path = GetPresetPath(presetId);

        if (!File.Exists(path))
        {
            throw new FileNotFoundException("找不到指定的预设文件。", path);
        }

        return ReadFileAsync(path, persistMigration: true, cancellationToken);
    }

    public async Task SaveAsync(
        AutomationPreset preset,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(preset);
        ValidateDomain(preset);
        var now = _timeProvider.GetUtcNow();
        var updatedAt = now < preset.CreatedAtUtc ? preset.CreatedAtUtc : now;
        var document = PresetDocument.FromDomain(preset, _applicationVersion, updatedAt);
        await WriteDocumentAsync(document, GetPresetPath(preset.Id), cancellationToken)
            .ConfigureAwait(false);
        preset.UpdatedAtUtc = updatedAt;
    }

    public Task<bool> ExistsAsync(
        Guid presetId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(File.Exists(GetPresetPath(presetId)));
    }

    public Task<AutomationPreset> ReadExternalAsync(
        string sourcePath,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourcePath);

        if (!string.Equals(
                Path.GetExtension(sourcePath),
                ".autoflow",
                StringComparison.OrdinalIgnoreCase))
        {
            throw new PresetFileException("只能导入 .autoflow 预设文件。");
        }

        return ReadFileAsync(
            Path.GetFullPath(sourcePath),
            persistMigration: false,
            cancellationToken);
    }

    public async Task<PresetImportResult> ImportAsync(
        AutomationPreset preset,
        PresetImportConflictResolution conflictResolution,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(preset);
        ValidateDomain(preset);
        var exists = await ExistsAsync(preset.Id, cancellationToken).ConfigureAwait(false);

        if (exists && conflictResolution == PresetImportConflictResolution.Cancel)
        {
            return new PresetImportResult(PresetImportOutcome.Cancelled, null);
        }

        if (exists && conflictResolution == PresetImportConflictResolution.CreateCopy)
        {
            var now = _timeProvider.GetUtcNow();
            var sourceDocument = PresetDocument.FromDomain(preset, _applicationVersion);
            sourceDocument.Id = Guid.NewGuid();
            sourceDocument.CreatedAt = now;
            sourceDocument.UpdatedAt = now;
            var copy = sourceDocument.ToDomain();
            await WriteDocumentAsync(
                    sourceDocument,
                    GetPresetPath(copy.Id),
                    cancellationToken)
                .ConfigureAwait(false);
            return new PresetImportResult(PresetImportOutcome.CreatedCopy, copy);
        }

        var document = PresetDocument.FromDomain(preset, _applicationVersion);
        await WriteDocumentAsync(document, GetPresetPath(preset.Id), cancellationToken)
            .ConfigureAwait(false);
        return new PresetImportResult(
            exists ? PresetImportOutcome.Replaced : PresetImportOutcome.Imported,
            preset);
    }

    public async Task ExportAsync(
        AutomationPreset preset,
        string destinationPath,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(preset);
        ArgumentException.ThrowIfNullOrWhiteSpace(destinationPath);
        ValidateDomain(preset);

        if (!string.Equals(
                Path.GetExtension(destinationPath),
                ".autoflow",
                StringComparison.OrdinalIgnoreCase))
        {
            throw new PresetFileException("导出文件必须使用 .autoflow 扩展名。");
        }

        var document = PresetDocument.FromDomain(preset, _applicationVersion);
        await WriteDocumentAsync(
                document,
                Path.GetFullPath(destinationPath),
                cancellationToken)
            .ConfigureAwait(false);
    }

    public Task DeleteAsync(Guid presetId, CancellationToken cancellationToken = default)
    {
        var path = GetPresetPath(presetId);
        if (File.Exists(path))
        {
            File.Delete(path);
        }

        return Task.CompletedTask;
    }

    private async Task<AutomationPreset> ReadFileAsync(
        string path,
        bool persistMigration,
        CancellationToken cancellationToken)
    {
        try
        {
            var json = await File.ReadAllTextAsync(path, cancellationToken).ConfigureAwait(false);
            var source = JsonNode.Parse(json, documentOptions: DocumentOptions)
                ?? throw new PresetFileException("预设文件内容为空。");
            var sourceVersion = source["schemaVersion"]?.GetValue<int>() ?? 1;
            var upgraded = _migrationPipeline.Upgrade(source);
            var document = upgraded.Deserialize<PresetDocument>(JsonOptions)
                ?? throw new PresetFileException("预设文件内容为空。");
            ValidateDocument(document);
            var preset = document.ToDomain();
            ValidateDomain(preset);
            if (persistMigration && sourceVersion < PresetSchema.CurrentVersion)
            {
                document.ApplicationVersion = _applicationVersion;
                await WriteDocumentAsync(document, path, cancellationToken).ConfigureAwait(false);
            }

            return preset;
        }
        catch (PresetFileException)
        {
            throw;
        }
        catch (Exception exception) when (
            exception is JsonException or FormatException or InvalidOperationException)
        {
            throw new PresetFileException($"无法读取预设文件“{Path.GetFileName(path)}”。", exception);
        }
    }

    private static async Task WriteDocumentAsync(
        PresetDocument document,
        string destinationPath,
        CancellationToken cancellationToken)
    {
        var directory = Path.GetDirectoryName(destinationPath)
            ?? throw new ArgumentException("预设路径必须包含目录。", nameof(destinationPath));
        Directory.CreateDirectory(directory);
        var temporaryPath = Path.Combine(
            directory,
            $".{Path.GetFileName(destinationPath)}.{Guid.NewGuid():N}.tmp");

        try
        {
            await using (var stream = new FileStream(
                temporaryPath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                bufferSize: 8192,
                FileOptions.Asynchronous | FileOptions.WriteThrough))
            {
                await JsonSerializer.SerializeAsync(
                        stream,
                        document,
                        JsonOptions,
                        cancellationToken)
                    .ConfigureAwait(false);
                await stream.FlushAsync(cancellationToken).ConfigureAwait(false);
            }

            File.Move(temporaryPath, destinationPath, overwrite: true);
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

    private void ValidateDomain(AutomationPreset preset)
    {
        if (preset.Id == Guid.Empty)
        {
            throw new PresetFileException("预设 ID 不能为空。");
        }

        if (preset.CreatedAtUtc == default || preset.UpdatedAtUtc == default)
        {
            throw new PresetFileException("预设创建和修改时间不能为空。");
        }

        if (preset.UpdatedAtUtc < preset.CreatedAtUtc)
        {
            throw new PresetFileException("预设修改时间不能早于创建时间。");
        }

        var validation = _validator.Validate(preset);

        if (validation.HasErrors)
        {
            var message = validation.Issues.First(issue =>
                issue.Severity == ValidationSeverity.Error).Message;
            throw new PresetFileException($"预设验证失败：{message}");
        }
    }

    private static void ValidateDocument(PresetDocument document)
    {
        if (document.SchemaVersion != PresetSchema.CurrentVersion)
        {
            throw new PresetFileException(
                $"预设 Schema 版本必须为 {PresetSchema.CurrentVersion}。");
        }

        if (string.IsNullOrWhiteSpace(document.ApplicationVersion))
        {
            throw new PresetFileException("预设缺少 applicationVersion。");
        }

        if (document.Loop is null || document.Actions is null)
        {
            throw new PresetFileException("预设缺少 loop 或 actions。");
        }
    }

    private static JsonSerializerOptions CreateJsonOptions()
    {
        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true,
            WriteIndented = true,
            AllowTrailingCommas = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            IgnoreReadOnlyProperties = true
        };
        options.Converters.Add(new JsonStringEnumConverter());
        options.Converters.Add(new AutomationActionJsonConverter());
        return options;
    }

    private static IEnumerable<IPresetMigration> CreateMigrations(
        IEnumerable<IPresetMigration>? migrations)
    {
        if (migrations is not null)
        {
            foreach (var migration in migrations)
            {
                yield return migration;
            }
        }

        yield return new SchemaOneToTwoMigration();
        yield return new SchemaTwoToThreeMigration();
        yield return new SchemaThreeToFourMigration();
        yield return new SchemaFourToFiveMigration();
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
}
