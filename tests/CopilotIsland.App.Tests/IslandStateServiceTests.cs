using CopilotIsland.App.Services;
using CopilotIsland.App.Services.Interfaces;
using CopilotIsland.App.Settings;
using CopilotIsland.Core;
using CopilotIsland.Windows.TerminalActivation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace CopilotIsland.App.Tests;

public sealed class IslandStateServiceTests
{
    [Fact]
    public void GetCurrentState_WithoutSurfaceConfiguration_UsesProductionIdleState()
    {
        var configuration = new ConfigurationBuilder().Build();
        var service = new IslandStateService(
            configuration,
            NullLogger<IslandStateService>.Instance);

        var state = service.GetCurrentState();

        Assert.Equal(IslandSurfaceKind.Idle, state.Surface.Kind);
        Assert.Null(state.ActiveSessionId);
        Assert.Empty(state.Sessions);
    }

    [Fact]
    public void GetCurrentState_UsesSurfaceFromConfiguration()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["COPILOTISLAND_SURFACE"] = "approval",
            })
            .Build();
        var service = new IslandStateService(
            configuration,
            NullLogger<IslandStateService>.Instance);

        var state = service.GetCurrentState();

        Assert.Equal(IslandSurfaceKind.ApprovalCard, state.Surface.Kind);
        Assert.NotNull(state.PendingApproval);
    }

    [Fact]
    public void Apply_UpdatesCurrentStateAndRaisesStateChanged()
    {
        var configuration = new ConfigurationBuilder().Build();
        var service = new IslandStateService(
            configuration,
            NullLogger<IslandStateService>.Instance);
        IslandViewState? changedState = null;
        service.StateChanged += (_, state) => changedState = state;

        var state = service.Apply(new SessionCompletedEvent("claude-main"));

        Assert.Equal(IslandSurfaceKind.CompletionCard, state.Surface.Kind);
        Assert.Same(state, changedState);
        Assert.Equal(state, service.GetCurrentState());
    }

    [Fact]
    public void Apply_QueuesCompletionBehindPendingQuestionAndShowsAfterResolution()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["COPILOTISLAND_SURFACE"] = "question",
            })
            .Build();
        var service = new IslandStateService(
            configuration,
            NullLogger<IslandStateService>.Instance,
            new FixedSettingsService());

        var queuedState = service.Apply(new SessionCompletedEvent("claude-main"));

        Assert.Equal(IslandSurfaceKind.QuestionCard, queuedState.Surface.Kind);
        Assert.Null(queuedState.CompletedSessionId);

        var next = service.Apply(new QuestionResolvedEvent("qoder-question"));

        Assert.Equal(IslandSurfaceKind.CompletionCard, next.Surface.Kind);
        Assert.Equal("claude-main", next.CompletedSessionId);
    }

    [Fact]
    public void Apply_QueuesCompletionBehindVisibleCompletionAndShowsAfterSurfaceChanges()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["COPILOTISLAND_SURFACE"] = "session-list",
            })
            .Build();
        var service = new IslandStateService(
            configuration,
            NullLogger<IslandStateService>.Instance,
            new FixedSettingsService());

        var first = service.Apply(new SessionCompletedEvent("claude-main"));
        var queued = service.Apply(new SessionCompletedEvent("gemini-docs"));

        Assert.Equal(IslandSurfaceKind.CompletionCard, first.Surface.Kind);
        Assert.Equal("claude-main", queued.CompletedSessionId);

        var next = service.Apply(new SurfaceChangedEvent(IslandSurface.SessionList));

        Assert.Equal(IslandSurfaceKind.CompletionCard, next.Surface.Kind);
        Assert.Equal("gemini-docs", next.CompletedSessionId);
    }

    [Fact]
    public void Apply_WhenCompletionAutoExpandDisabled_IgnoresCompletionPopup()
    {
        var configuration = new ConfigurationBuilder().Build();
        var service = new IslandStateService(
            configuration,
            NullLogger<IslandStateService>.Instance,
            new FixedSettingsService(new CopilotIslandSettings
            {
                Behavior = new BehaviorSettings
                {
                    AutoExpandOnCompletion = false,
                },
            }));

        var state = service.Apply(new SessionCompletedEvent("claude-main"));

        Assert.NotEqual(IslandSurfaceKind.CompletionCard, state.Surface.Kind);
        Assert.Null(state.CompletedSessionId);
    }

    [Fact]
    public void Apply_WhenSmartSuppressMatchesVisibleSession_IgnoresCompletionPopup()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["COPILOTISLAND_SURFACE"] = "session-list",
            })
            .Build();
        var visibility = new RecordingTerminalVisibilityService
        {
            IsVisible = true,
        };
        var service = new IslandStateService(
            configuration,
            NullLogger<IslandStateService>.Instance,
            new FixedSettingsService(),
            visibility);

        var state = service.Apply(new SessionCompletedEvent("claude-main"));

        Assert.NotEqual(IslandSurfaceKind.CompletionCard, state.Surface.Kind);
        Assert.Null(state.CompletedSessionId);
        Assert.NotNull(visibility.Target);
        Assert.Equal("claude-main", visibility.Target.SessionId);
    }

    [Fact]
    public void Apply_WhenSmartSuppressDisabled_ShowsCompletionPopup()
    {
        var configuration = new ConfigurationBuilder().Build();
        var visibility = new RecordingTerminalVisibilityService
        {
            IsVisible = true,
        };
        var service = new IslandStateService(
            configuration,
            NullLogger<IslandStateService>.Instance,
            new FixedSettingsService(new CopilotIslandSettings
            {
                Behavior = new BehaviorSettings
                {
                    SmartSuppress = false,
                },
            }),
            visibility);

        var state = service.Apply(new SessionCompletedEvent("claude-main"));

        Assert.Equal(IslandSurfaceKind.CompletionCard, state.Surface.Kind);
        Assert.Null(visibility.Target);
    }

    private sealed class FixedSettingsService(CopilotIslandSettings? settings = null) : ISettingsService
    {
        public event EventHandler<CopilotIslandSettings>? SettingsChanged;

        public CopilotIslandSettings Current { get; private set; } = settings ?? new CopilotIslandSettings();

        public CopilotIslandSettings Update(Func<CopilotIslandSettings, CopilotIslandSettings> update)
        {
            Current = update(Current);
            SettingsChanged?.Invoke(this, Current);
            return Current;
        }
    }

    private sealed class RecordingTerminalVisibilityService : ITerminalVisibilityService
    {
        public bool IsVisible { get; init; }

        public TerminalActivationTarget? Target { get; private set; }

        public bool IsSessionVisible(TerminalActivationTarget target)
        {
            Target = target;
            return IsVisible;
        }
    }
}
