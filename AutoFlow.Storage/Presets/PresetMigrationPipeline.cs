using System.Text.Json.Nodes;
using AutoFlow.Core.Automation.Presets;

namespace AutoFlow.Storage.Presets;

internal sealed class PresetMigrationPipeline
{
    private readonly IReadOnlyDictionary<int, IPresetMigration> _migrations;

    public PresetMigrationPipeline(IEnumerable<IPresetMigration>? migrations)
    {
        var migrationList = migrations?.ToArray() ?? [];

        if (migrationList.Any(migration => migration.ToVersion != migration.FromVersion + 1))
        {
            throw new ArgumentException("预设迁移必须只前进一个 Schema 版本。", nameof(migrations));
        }

        if (migrationList.GroupBy(migration => migration.FromVersion).Any(group => group.Count() > 1))
        {
            throw new ArgumentException("同一个 Schema 版本只能配置一个迁移器。", nameof(migrations));
        }

        _migrations = migrationList.ToDictionary(migration => migration.FromVersion);
    }

    public JsonNode Upgrade(JsonNode source)
    {
        ArgumentNullException.ThrowIfNull(source);
        var current = ReadVersion(source);

        if (current > PresetSchema.CurrentVersion)
        {
            throw new PresetFileException(
                $"预设 Schema 版本 {current} 高于当前支持的版本 {PresetSchema.CurrentVersion}。");
        }

        var result = source.DeepClone();

        while (current < PresetSchema.CurrentVersion)
        {
            if (!_migrations.TryGetValue(current, out var migration))
            {
                throw new PresetFileException(
                    $"缺少从 Schema {current} 到 {current + 1} 的预设迁移器。");
            }

            result = migration.Migrate(result)
                ?? throw new PresetFileException($"Schema {current} 迁移返回了空内容。");
            var migratedVersion = ReadVersion(result);

            if (migratedVersion != migration.ToVersion)
            {
                throw new PresetFileException(
                    $"Schema {current} 迁移结果版本应为 {migration.ToVersion}，实际为 {migratedVersion}。");
            }

            current = migratedVersion;
        }

        return result;
    }

    private static int ReadVersion(JsonNode source)
    {
        try
        {
            return source["schemaVersion"]?.GetValue<int>()
                ?? throw new PresetFileException("预设缺少 schemaVersion。");
        }
        catch (InvalidOperationException exception)
        {
            throw new PresetFileException("预设 schemaVersion 不是有效整数。", exception);
        }
    }
}
