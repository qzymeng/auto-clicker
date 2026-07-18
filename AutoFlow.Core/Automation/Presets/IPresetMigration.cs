using System.Text.Json.Nodes;

namespace AutoFlow.Core.Automation.Presets;

public interface IPresetMigration
{
    int FromVersion { get; }

    int ToVersion { get; }

    JsonNode Migrate(JsonNode source);
}
