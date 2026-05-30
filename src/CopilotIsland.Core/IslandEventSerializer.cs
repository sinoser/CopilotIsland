using System.Text.Json;
using System.Text.Json.Serialization;

namespace CopilotIsland.Core;

public static class IslandEventSerializer
{
    public static JsonSerializerOptions Options { get; } = CreateOptions();

    public static string Serialize(IslandEvent islandEvent)
    {
        return JsonSerializer.Serialize(islandEvent, Options);
    }

    public static IslandEvent? Deserialize(string json)
    {
        return JsonSerializer.Deserialize<IslandEvent>(json, Options);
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

        options.TypeInfoResolverChain.Insert(0, IslandJsonContext.Default);
        return options;
    }
}

[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    UseStringEnumConverter = true,
    WriteIndented = false)]
[JsonSerializable(typeof(IslandEvent))]
[JsonSerializable(typeof(SessionUpdatedEvent))]
[JsonSerializable(typeof(SessionRemovedEvent))]
[JsonSerializable(typeof(SurfaceChangedEvent))]
[JsonSerializable(typeof(ApprovalRequestedEvent))]
[JsonSerializable(typeof(ApprovalResolvedEvent))]
[JsonSerializable(typeof(QuestionRequestedEvent))]
[JsonSerializable(typeof(QuestionResolvedEvent))]
[JsonSerializable(typeof(SessionCompletedEvent))]
public sealed partial class IslandJsonContext : JsonSerializerContext;
