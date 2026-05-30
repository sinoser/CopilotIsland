using System.Text.Json;
using System.Text.Json.Serialization;

namespace CopilotIsland.Core;

public static class BridgeMessageSerializer
{
    public static JsonSerializerOptions Options { get; } = CreateOptions();

    public static string SerializeMessage(BridgeMessage message)
    {
        return JsonSerializer.Serialize(message, Options);
    }

    public static BridgeMessage? DeserializeMessage(string json)
    {
        return JsonSerializer.Deserialize<BridgeMessage>(json, Options);
    }

    public static string SerializeResponse(BridgeResponse response)
    {
        return JsonSerializer.Serialize(response, Options);
    }

    public static BridgeResponse? DeserializeResponse(string json)
    {
        return JsonSerializer.Deserialize<BridgeResponse>(json, Options);
    }

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            WriteIndented = false,
            Converters =
            {
                new JsonStringEnumConverter(JsonNamingPolicy.CamelCase),
            },
        };

        options.TypeInfoResolverChain.Insert(0, BridgeJsonContext.Default);
        options.TypeInfoResolverChain.Add(IslandJsonContext.Default);
        return options;
    }
}

[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    UseStringEnumConverter = true,
    WriteIndented = false)]
[JsonSerializable(typeof(BridgeMessage))]
[JsonSerializable(typeof(EventBridgeMessage))]
[JsonSerializable(typeof(ApprovalRequestBridgeMessage))]
[JsonSerializable(typeof(QuestionRequestBridgeMessage))]
[JsonSerializable(typeof(ApprovalResponseBridgeMessage))]
[JsonSerializable(typeof(QuestionResponseBridgeMessage))]
[JsonSerializable(typeof(BridgeResponse))]
[JsonSerializable(typeof(AcknowledgedBridgeResponse))]
[JsonSerializable(typeof(ApprovalBridgeResponse))]
[JsonSerializable(typeof(QuestionBridgeResponse))]
[JsonSerializable(typeof(ErrorBridgeResponse))]
public sealed partial class BridgeJsonContext : JsonSerializerContext;
