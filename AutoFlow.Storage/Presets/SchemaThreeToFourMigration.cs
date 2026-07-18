using System.Text.Json.Nodes;
using AutoFlow.Core.Automation.Presets;

namespace AutoFlow.Storage.Presets;

internal sealed class SchemaThreeToFourMigration : IPresetMigration
{
    public int FromVersion => 3;

    public int ToVersion => 4;

    public JsonNode Migrate(JsonNode source)
    {
        ArgumentNullException.ThrowIfNull(source);
        var result = source.DeepClone();
        var root = result.AsObject();

        if (root["windowTarget"] is JsonObject windowTarget &&
            !windowTarget.ContainsKey("titleMatchMode"))
        {
            windowTarget["titleMatchMode"] = "Exact";
        }

        root["schemaVersion"] = ToVersion;
        return result;
    }
}
