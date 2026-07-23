using System.Text.Json.Nodes;
using AutoFlow.Core.Automation.Presets;

namespace AutoFlow.Storage.Presets;

internal sealed class SchemaFourToFiveMigration : IPresetMigration
{
    public int FromVersion => 4;

    public int ToVersion => 5;

    public JsonNode Migrate(JsonNode source)
    {
        ArgumentNullException.ThrowIfNull(source);
        var result = source.DeepClone();
        var root = result.AsObject();

        if (!root.ContainsKey("category"))
        {
            root["category"] = string.Empty;
        }

        root["schemaVersion"] = ToVersion;
        return result;
    }
}
