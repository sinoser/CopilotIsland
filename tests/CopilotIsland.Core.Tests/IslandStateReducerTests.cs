namespace CopilotIsland.Core.Tests;

public sealed class IslandStateReducerTests
{
    [Fact]
    public void Apply_SessionUpdated_AddsSessionAndActivatesSessionList()
    {
        var state = DesignTimeIslandState.Create(IslandSurfaceKind.Idle);
        var next = IslandStateReducer.Apply(
            state,
            new SessionUpdatedEvent(
                "codex-live",
                new SessionSnapshot
                {
                    Source = "codex",
                    Status = AgentStatus.Running,
                    CurrentTool = "Edit",
                }));

        Assert.Equal(IslandSurfaceKind.SessionList, next.Surface.Kind);
        Assert.Equal("codex-live", next.ActiveSessionId);
        Assert.Equal("codex-live", next.Sessions["codex-live"].ProviderSessionId);
    }

    [Fact]
    public void Apply_ApprovalRequested_SwitchesToApprovalSurface()
    {
        var state = DesignTimeIslandState.Create();
        var approval = new ApprovalRequestSnapshot(
            "claude-main",
            "Bash",
            "dotnet test",
            "dotnet test CopilotIsland.slnx",
            ["Allow", "Deny"],
            QueuePosition: 1,
            QueueTotal: 1);

        var next = IslandStateReducer.Apply(state, new ApprovalRequestedEvent(approval));

        Assert.Equal(IslandSurfaceKind.ApprovalCard, next.Surface.Kind);
        Assert.Equal("claude-main", next.Surface.SessionId);
        Assert.Equal(approval, next.PendingApproval);
    }

    [Fact]
    public void Apply_QuestionResolved_ClearsQuestionAndReturnsToSessionList()
    {
        var state = DesignTimeIslandState.Create(IslandSurfaceKind.QuestionCard);

        var next = IslandStateReducer.Apply(state, new QuestionResolvedEvent("qoder-question"));

        Assert.Equal(IslandSurfaceKind.SessionList, next.Surface.Kind);
        Assert.Null(next.PendingQuestion);
    }
}
