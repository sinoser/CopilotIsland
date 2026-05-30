using CopilotIsland.App.Services;
using CopilotIsland.Core;
using Microsoft.Extensions.Logging.Abstractions;

namespace CopilotIsland.App.Tests;

public sealed class PromptResponseServiceTests
{
    [Fact]
    public async Task RequestApprovalAsync_WaitsUntilResolvedAndClearsPrompt()
    {
        var stateService = new RecordingIslandStateService();
        var service = new PromptResponseService(
            stateService,
            NullLogger<PromptResponseService>.Instance);
        var request = new ApprovalRequestedEvent(
            new ApprovalRequestSnapshot("session-1", "Bash", "run command", "dotnet test", ["Allow"], 1, 1));

        var task = service.RequestApprovalAsync(request, CancellationToken.None);
        Assert.Equal(IslandSurfaceKind.ApprovalCard, stateService.Current.Surface.Kind);

        var resolved = service.ResolveApproval("session-1", ApprovalDecision.Allow);
        var response = await task;

        Assert.True(resolved);
        Assert.Equal(ApprovalDecision.Allow, response.Decision);
        Assert.Equal(IslandSurfaceKind.SessionList, stateService.Current.Surface.Kind);
    }

    [Fact]
    public async Task RequestQuestionAsync_WaitsUntilResolvedAndReturnsSelectedOptions()
    {
        var stateService = new RecordingIslandStateService();
        var service = new PromptResponseService(
            stateService,
            NullLogger<PromptResponseService>.Instance);
        var request = new QuestionRequestedEvent(
            new QuestionRequestSnapshot(
                "session-1",
                "Pick one",
                [new QuestionOptionSnapshot("A", "Option A")],
                false,
                true,
                1,
                1));

        var task = service.RequestQuestionAsync(request, CancellationToken.None);
        Assert.Equal(IslandSurfaceKind.QuestionCard, stateService.Current.Surface.Kind);

        var resolved = service.ResolveQuestion("session-1", ["A"], null, skipped: false);
        var response = await task;

        Assert.True(resolved);
        Assert.Equal(["A"], response.SelectedOptions);
        Assert.False(response.Skipped);
        Assert.Equal(IslandSurfaceKind.SessionList, stateService.Current.Surface.Kind);
    }

    private sealed class RecordingIslandStateService : CopilotIsland.App.Services.Interfaces.IIslandStateService
    {
        public IslandViewState Current { get; private set; } = DesignTimeIslandState.Create();

        public event EventHandler<IslandViewState>? StateChanged;

        public IslandViewState GetCurrentState()
        {
            return Current;
        }

        public IslandViewState Apply(IslandEvent islandEvent)
        {
            Current = IslandStateReducer.Apply(Current, islandEvent);
            StateChanged?.Invoke(this, Current);
            return Current;
        }
    }
}
