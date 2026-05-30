namespace CopilotIsland.Core.Tests;

public sealed class IslandEventSerializerTests
{
    [Fact]
    public void SerializeDeserialize_SessionUpdated_RoundTripsEventContract()
    {
        IslandEvent islandEvent = new SessionUpdatedEvent(
            "codex-live",
            new SessionSnapshot
            {
                Source = "codex",
                Status = AgentStatus.Running,
                CurrentTool = "Edit",
                ProviderSessionId = "codex-live",
            });

        var json = IslandEventSerializer.Serialize(islandEvent);
        var deserialized = IslandEventSerializer.Deserialize(json);

        Assert.Contains("\"type\":\"session-updated\"", json);
        var sessionUpdated = Assert.IsType<SessionUpdatedEvent>(deserialized);
        Assert.Equal("codex-live", sessionUpdated.SessionId);
        Assert.Equal("codex", sessionUpdated.Session.Source);
        Assert.Equal(AgentStatus.Running, sessionUpdated.Session.Status);
    }
}
