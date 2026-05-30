namespace CopilotIsland.Core.Tests;

public sealed class DesignTimeIslandStateTests
{
    [Fact]
    public void Create_ProvidesRepresentativeSessionListFixture()
    {
        var state = DesignTimeIslandState.Create();

        Assert.Equal(IslandSurfaceKind.SessionList, state.Surface.Kind);
        Assert.Equal(4, state.Sessions.Count);
        Assert.Equal("claude-main", state.ActiveSessionId);
        Assert.Contains(state.Sessions.Values, session => session.Status == AgentStatus.WaitingApproval);
    }

    [Theory]
    [InlineData("collapsed", IslandSurfaceKind.Collapsed)]
    [InlineData("idle", IslandSurfaceKind.Idle)]
    [InlineData("session-list", IslandSurfaceKind.SessionList)]
    [InlineData("approval", IslandSurfaceKind.ApprovalCard)]
    [InlineData("question", IslandSurfaceKind.QuestionCard)]
    [InlineData("completion", IslandSurfaceKind.CompletionCard)]
    public void Create_SurfaceName_ProvidesRequestedFixture(string surfaceName, IslandSurfaceKind expected)
    {
        var state = DesignTimeIslandState.Create(surfaceName);

        Assert.Equal(expected, state.Surface.Kind);
    }

    [Fact]
    public void Create_ApprovalFixture_ProvidesBlockingPrompt()
    {
        var state = DesignTimeIslandState.Create(IslandSurfaceKind.ApprovalCard);

        Assert.NotNull(state.PendingApproval);
        Assert.Equal("gemini-docs", state.PendingApproval.SessionId);
        Assert.Equal("Bash", state.PendingApproval.Tool);
        Assert.Equal(AgentStatus.WaitingApproval, state.Sessions[state.PendingApproval.SessionId].Status);
    }

    [Fact]
    public void Create_QuestionFixture_ProvidesQuestionOptions()
    {
        var state = DesignTimeIslandState.Create(IslandSurfaceKind.QuestionCard);

        Assert.NotNull(state.PendingQuestion);
        Assert.Equal("qoder-question", state.PendingQuestion.SessionId);
        Assert.NotEmpty(state.PendingQuestion.Options);
        Assert.True(state.PendingQuestion.AllowsFreeText);
    }
}
