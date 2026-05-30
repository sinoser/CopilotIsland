namespace CopilotIsland.Core;

public sealed record ChatMessage(bool IsUser, string Text);

public sealed record ToolHistoryEntry(
    string Tool,
    string? Description,
    DateTimeOffset Timestamp,
    bool Success,
    string? AgentType);

public sealed record SessionSnapshot
{
    public AgentStatus Status { get; init; } = AgentStatus.Idle;
    public string? CurrentTool { get; init; }
    public string? ToolDescription { get; init; }
    public DateTimeOffset LastActivity { get; init; } = DateTimeOffset.Now;
    public string? Cwd { get; init; }
    public string? Model { get; init; }
    public string Source { get; init; } = "claude";
    public string? ProviderSessionId { get; init; }
    public string? SessionTitle { get; init; }
    public string? LastUserPrompt { get; init; }
    public string? LastAssistantMessage { get; init; }
    public IReadOnlyList<ChatMessage> RecentMessages { get; init; } = [];
    public IReadOnlyList<ToolHistoryEntry> ToolHistory { get; init; } = [];
    public bool IsRemote { get; init; }

    public string DisplayName
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(SessionTitle))
            {
                return SessionTitle;
            }

            if (!string.IsNullOrWhiteSpace(Cwd))
            {
                var trimmed = Cwd.TrimEnd('\\', '/');
                var name = Path.GetFileName(trimmed);
                if (!string.IsNullOrWhiteSpace(name))
                {
                    return name;
                }
            }

            return ProviderSessionId is { Length: > 8 }
                ? ProviderSessionId[..8]
                : ProviderSessionId ?? Source;
        }
    }

    public string StatusLabel => Status switch
    {
        AgentStatus.Idle => "idle",
        AgentStatus.Processing => "thinking",
        AgentStatus.Running => CurrentTool ?? "running",
        AgentStatus.WaitingApproval => "approval",
        AgentStatus.WaitingQuestion => "question",
        _ => "unknown",
    };

    public string ActivityLabel => ToolDescription ?? CurrentTool ?? StatusLabel;
}
