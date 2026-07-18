using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using AutoFlow.Core.Automation.Models;

namespace AutoFlow.Storage.Presets;

internal sealed class AutomationActionJsonConverter : JsonConverter<AutomationAction>
{
    public override AutomationAction Read(
        ref Utf8JsonReader reader,
        Type typeToConvert,
        JsonSerializerOptions options)
    {
        using var document = JsonDocument.ParseValue(ref reader);
        var root = document.RootElement;

        if (!root.TryGetProperty("kind", out var kindElement) ||
            kindElement.ValueKind != JsonValueKind.String)
        {
            throw new JsonException("动作缺少 kind 判别字段。");
        }

        var actionType = kindElement.GetString() switch
        {
            "mouse" => typeof(MouseAction),
            "keyboard" => typeof(KeyboardAction),
            "textInput" => typeof(TextInputAction),
            "delay" => typeof(DelayAction),
            "group" => typeof(ActionGroup),
            var kind => throw new JsonException($"不支持的动作 kind：{kind}。")
        };

        return (AutomationAction?)JsonSerializer.Deserialize(
                root.GetRawText(),
                actionType,
                options)
            ?? throw new JsonException("动作内容为空。");
    }

    public override void Write(
        Utf8JsonWriter writer,
        AutomationAction value,
        JsonSerializerOptions options)
    {
        var kind = value switch
        {
            MouseAction => "mouse",
            KeyboardAction => "keyboard",
            TextInputAction => "textInput",
            DelayAction => "delay",
            ActionGroup => "group",
            _ => throw new JsonException($"不支持的动作类型：{value.GetType().Name}。")
        };
        var node = JsonSerializer.SerializeToNode(value, value.GetType(), options)?.AsObject()
            ?? throw new JsonException("无法序列化动作。");
        node["kind"] = kind;
        node.WriteTo(writer, options);
    }
}
