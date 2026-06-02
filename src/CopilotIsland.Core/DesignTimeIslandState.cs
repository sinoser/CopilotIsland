namespace CopilotIsland.Core;

public sealed record IslandViewState(
    IslandSurface Surface,
    string? ActiveSessionId,
    IReadOnlyDictionary<string, SessionSnapshot> Sessions,
    ApprovalRequestSnapshot? PendingApproval = null,
    QuestionRequestSnapshot? PendingQuestion = null,
    string? CompletedSessionId = null)
{
    public static IslandViewState Empty { get; } =
        new(IslandSurface.Idle, null, new Dictionary<string, SessionSnapshot>());
}

public static class DesignTimeIslandState
{
    public static IslandViewState Create(string? surfaceName)
    {
        return Create(ParseSurfaceKind(surfaceName));
    }

    public static IslandViewState Create(IslandSurfaceKind surfaceKind = IslandSurfaceKind.SessionList)
    {
        var sessions = new Dictionary<string, SessionSnapshot>
        {
            ["claude-main"] = new()
            {
                Source = "claude",
                Status = AgentStatus.Running,
                CurrentTool = "Edit",
                ToolDescription = "NotchPanelView.swift",
                Cwd = @"C:\Users\zhouh\Desktop\CopilotIsland",
                Model = "claude-sonnet",
                ProviderSessionId = "claude-main",
                LastUserPrompt = "Port the island panel to Windows.",
                LastAssistantMessage = "Rebuilding the overlay shell with WPF.",
                RecentMessages =
                [
                    new ChatMessage(true, "Port the island panel to Windows."),
                    new ChatMessage(false, "Rebuilding the overlay shell with WPF."),
                ],
                ToolHistory =
                [
                    new ToolHistoryEntry("Read", "NotchPanelView.swift", DateTimeOffset.Now.AddMinutes(-6), true, null),
                    new ToolHistoryEntry("Edit", "OverlayWindow.xaml", DateTimeOffset.Now.AddMinutes(-1), true, null),
                ],
            },
            ["codex-review"] = new()
            {
                Source = "codex",
                Status = AgentStatus.Processing,
                Cwd = @"C:\Users\zhouh\Desktop\CopilotIsland\src",
                Model = "gpt-5",
                ProviderSessionId = "codex-review",
                LastUserPrompt = "Check the WPF shell plan.",
                LastAssistantMessage = "Reviewing DPI and topmost behavior.",
                RecentMessages =
                [
                    new ChatMessage(true, "Check the WPF shell plan."),
                    new ChatMessage(false, "Reviewing DPI and topmost behavior."),
                ],
            },
            ["gemini-docs"] = new()
            {
                Source = "gemini",
                Status = AgentStatus.WaitingApproval,
                CurrentTool = "Bash",
                ToolDescription = "dotnet build",
                Cwd = @"C:\Users\zhouh\Desktop\CopilotIsland",
                ProviderSessionId = "gemini-docs",
                LastUserPrompt = "Verify the migration docs.",
                RecentMessages =
                [
                    new ChatMessage(true, "Verify the migration docs."),
                ],
            },
            ["qoder-question"] = new()
            {
                Source = "qoder",
                Status = AgentStatus.WaitingQuestion,
                CurrentTool = "AskUserQuestion",
                ToolDescription = "migration scope",
                Cwd = @"C:\Users\zhouh\Desktop\CopilotIsland",
                Model = "qoder-agent",
                ProviderSessionId = "qoder-question",
                LastUserPrompt = "Clarify the Windows parity milestone.",
                RecentMessages =
                [
                    new ChatMessage(true, "Clarify the Windows parity milestone."),
                    new ChatMessage(false, "Waiting for a product decision."),
                ],
            },
        };

        return surfaceKind switch
        {
            IslandSurfaceKind.Collapsed => new IslandViewState(IslandSurface.Collapsed, "claude-main", sessions),
            IslandSurfaceKind.Idle => new IslandViewState(IslandSurface.Idle, null, new Dictionary<string, SessionSnapshot>()),
            IslandSurfaceKind.ApprovalCard => new IslandViewState(
                IslandSurface.ApprovalCard("gemini-docs"),
                "gemini-docs",
                sessions,
                PendingApproval: new ApprovalRequestSnapshot(
                    "gemini-docs",
                    "Bash",
                    "dotnet build",
                    "dotnet build CopilotIsland.slnx",
                    ["Allow", "Always", "Deny"],
                    QueuePosition: 1,
                    QueueTotal: 2)),
            IslandSurfaceKind.QuestionCard => new IslandViewState(
                IslandSurface.QuestionCard("qoder-question"),
                "qoder-question",
                sessions,
                PendingQuestion: new QuestionRequestSnapshot(
                    "qoder-question",
                    "Which Windows parity state should block provider integration?",
                    [
                        new QuestionOptionSnapshot("UI parity", "Finish all island states before hook data."),
                        new QuestionOptionSnapshot("IPC first", "Connect Named Pipe bridge before polishing states."),
                        new QuestionOptionSnapshot("Provider smoke", "Prioritize one real CLI end to end."),
                    ],
                    AllowsMultiple: false,
                    AllowsFreeText: true,
                    QueuePosition: 1,
                    QueueTotal: 1)),
            IslandSurfaceKind.CompletionCard => new IslandViewState(
                IslandSurface.CompletionCard("codex-review"),
                "codex-review",
                sessions,
                CompletedSessionId: "codex-review"),
            _ => new IslandViewState(IslandSurface.SessionList, "claude-main", sessions),
        };
    }

    private static IslandSurfaceKind ParseSurfaceKind(string? surfaceName)
    {
        if (string.IsNullOrWhiteSpace(surfaceName))
        {
            return IslandSurfaceKind.SessionList;
        }

        return surfaceName.Trim().ToLowerInvariant() switch
        {
            "collapsed" => IslandSurfaceKind.Collapsed,
            "idle" => IslandSurfaceKind.Idle,
            "session" or "sessions" or "sessionlist" or "session-list" => IslandSurfaceKind.SessionList,
            "approval" or "approvalcard" or "approval-card" => IslandSurfaceKind.ApprovalCard,
            "question" or "questioncard" or "question-card" => IslandSurfaceKind.QuestionCard,
            "completion" or "complete" or "completioncard" or "completion-card" => IslandSurfaceKind.CompletionCard,
            _ => IslandSurfaceKind.SessionList,
        };
    }
}
