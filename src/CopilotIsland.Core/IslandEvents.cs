using System.Text.Json.Serialization;

namespace CopilotIsland.Core;

[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(SessionUpdatedEvent), "session-updated")]
[JsonDerivedType(typeof(SessionRemovedEvent), "session-removed")]
[JsonDerivedType(typeof(SurfaceChangedEvent), "surface-changed")]
[JsonDerivedType(typeof(ApprovalRequestedEvent), "approval-requested")]
[JsonDerivedType(typeof(ApprovalResolvedEvent), "approval-resolved")]
[JsonDerivedType(typeof(QuestionRequestedEvent), "question-requested")]
[JsonDerivedType(typeof(QuestionResolvedEvent), "question-resolved")]
[JsonDerivedType(typeof(SessionCompletedEvent), "session-completed")]
public abstract record IslandEvent
{
    public DateTimeOffset Timestamp { get; init; } = DateTimeOffset.UtcNow;
}

public sealed record SessionUpdatedEvent(
    string SessionId,
    SessionSnapshot Session,
    bool Activate = true) : IslandEvent;

public sealed record SessionRemovedEvent(string SessionId) : IslandEvent;

public sealed record SurfaceChangedEvent(IslandSurface Surface, string? ActiveSessionId = null) : IslandEvent;

public sealed record ApprovalRequestedEvent(ApprovalRequestSnapshot Approval) : IslandEvent;

public sealed record ApprovalResolvedEvent(string SessionId) : IslandEvent;

public sealed record QuestionRequestedEvent(QuestionRequestSnapshot Question) : IslandEvent;

public sealed record QuestionResolvedEvent(string SessionId) : IslandEvent;

public sealed record SessionCompletedEvent(string SessionId) : IslandEvent;
