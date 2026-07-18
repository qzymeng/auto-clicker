using System.Text.Json.Nodes;
using AutoFlow.Core.Automation.Presets;

namespace AutoFlow.Storage.Presets;

internal sealed class SchemaOneToTwoMigration : IPresetMigration
{
    public int FromVersion => 1;

    public int ToVersion => 2;

    public JsonNode Migrate(JsonNode source)
    {
        ArgumentNullException.ThrowIfNull(source);
        var result = source.DeepClone();
        AddOriginalWaits(result);
        result["schemaVersion"] = ToVersion;
        return result;
    }

    private static void AddOriginalWaits(JsonNode node)
    {
        if (node is JsonObject jsonObject)
        {
            AddOriginalWait(jsonObject["beforeWait"] as JsonObject);
            AddOriginalWait(jsonObject["afterWait"] as JsonObject);

            foreach (var child in jsonObject.Select(property => property.Value).OfType<JsonNode>())
            {
                AddOriginalWaits(child);
            }
        }
        else if (node is JsonArray jsonArray)
        {
            foreach (var child in jsonArray.OfType<JsonNode>())
            {
                AddOriginalWaits(child);
            }
        }
    }

    private static void AddOriginalWait(JsonObject? wait)
    {
        if (wait is null || wait.ContainsKey("originalDurationMs"))
        {
            return;
        }

        var mode = wait["mode"]?.GetValue<string>();
        wait["originalDurationMs"] = string.Equals(mode, "Fixed", StringComparison.OrdinalIgnoreCase)
            ? wait["durationMs"]?.GetValue<int>() ?? 0
            : 0;
    }
}
