using System.Text.Json.Nodes;
using AutoFlow.Core.Automation.Presets;

namespace AutoFlow.Storage.Presets;

internal sealed class SchemaTwoToThreeMigration : IPresetMigration
{
    public int FromVersion => 2;

    public int ToVersion => 3;

    public JsonNode Migrate(JsonNode source)
    {
        ArgumentNullException.ThrowIfNull(source);
        var result = source.DeepClone();
        var root = result.AsObject();
        root["targetMode"] = "GlobalScreen";
        root["windowTarget"] = null;
        root["displayEnvironment"] = new JsonObject
        {
            ["monitors"] = new JsonArray()
        };
        AddMonitorCoordinateSpace(result);
        root["schemaVersion"] = ToVersion;
        return result;
    }

    private static void AddMonitorCoordinateSpace(JsonNode node)
    {
        if (node is JsonObject jsonObject)
        {
            if (jsonObject.ContainsKey("monitorDeviceName") &&
                !jsonObject.ContainsKey("coordinateSpace"))
            {
                jsonObject["coordinateSpace"] = "Monitor";
            }

            foreach (var child in jsonObject.Select(property => property.Value).OfType<JsonNode>())
            {
                AddMonitorCoordinateSpace(child);
            }
        }
        else if (node is JsonArray jsonArray)
        {
            foreach (var child in jsonArray.OfType<JsonNode>())
            {
                AddMonitorCoordinateSpace(child);
            }
        }
    }
}
