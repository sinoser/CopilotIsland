namespace CopilotIsland.Core;

public sealed record IslandSurface(IslandSurfaceKind Kind, string? SessionId = null)
{
    public static IslandSurface Collapsed { get; } = new(IslandSurfaceKind.Collapsed);
    public static IslandSurface Idle { get; } = new(IslandSurfaceKind.Idle);
    public static IslandSurface SessionList { get; } = new(IslandSurfaceKind.SessionList);
    public static IslandSurface ApprovalCard(string sessionId) => new(IslandSurfaceKind.ApprovalCard, sessionId);
    public static IslandSurface QuestionCard(string sessionId) => new(IslandSurfaceKind.QuestionCard, sessionId);
    public static IslandSurface CompletionCard(string sessionId) => new(IslandSurfaceKind.CompletionCard, sessionId);

    public bool IsExpanded => Kind is IslandSurfaceKind.SessionList
        or IslandSurfaceKind.ApprovalCard
        or IslandSurfaceKind.QuestionCard
        or IslandSurfaceKind.CompletionCard;
}

public enum IslandSurfaceKind
{
    Collapsed,
    Idle,
    SessionList,
    ApprovalCard,
    QuestionCard,
    CompletionCard,
}
