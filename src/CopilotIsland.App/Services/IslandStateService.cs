using CopilotIsland.App.Services.Interfaces;
using CopilotIsland.Core;
using CopilotIsland.Windows.TerminalActivation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace CopilotIsland.App.Services;

public sealed class IslandStateService : IIslandStateService
{
    private const string SurfaceConfigurationKey = "COPILOTISLAND_SURFACE";
    private readonly IslandStateStore store;
    private readonly ILogger<IslandStateService> logger;
    private readonly ISettingsService? settingsService;
    private readonly ITerminalVisibilityService? terminalVisibilityService;
    private readonly Queue<SessionCompletedEvent> completionQueue = new();

    public IslandStateService(
        IConfiguration configuration,
        ILogger<IslandStateService> logger,
        ISettingsService? settingsService = null,
        ITerminalVisibilityService? terminalVisibilityService = null)
    {
        this.logger = logger;
        this.settingsService = settingsService;
        this.terminalVisibilityService = terminalVisibilityService;

        var surfaceName = configuration[SurfaceConfigurationKey];
        var initialState = string.IsNullOrWhiteSpace(surfaceName)
            ? IslandViewState.Empty
            : DesignTimeIslandState.Create(surfaceName);
        store = new IslandStateStore(initialState);
        store.StateChanged += (_, state) => StateChanged?.Invoke(this, state);

        logger.LogInformation(
            "Loaded initial island state {SurfaceKind} from {ConfigurationKey}={SurfaceName}",
            initialState.Surface.Kind,
            SurfaceConfigurationKey,
            surfaceName ?? "<default>");
    }

    public event EventHandler<IslandViewState>? StateChanged;

    public IslandViewState GetCurrentState()
    {
        return store.CurrentState;
    }

    public IslandViewState Apply(IslandEvent islandEvent)
    {
        var state = islandEvent is SessionCompletedEvent sessionCompleted
            ? ApplySessionCompleted(sessionCompleted)
            : ApplyAndDrainCompletionQueue(islandEvent);
        logger.LogDebug(
            "Applied island event {EventType}; surface is now {SurfaceKind}",
            islandEvent.GetType().Name,
            state.Surface.Kind);
        return state;
    }

    private IslandViewState ApplySessionCompleted(SessionCompletedEvent islandEvent)
    {
        if (!ShouldAutoExpandCompletion)
        {
            logger.LogInformation(
                "Ignored completion auto-expand for session {SessionId} because it is disabled by settings.",
                islandEvent.SessionId);
            return store.CurrentState;
        }

        var current = store.CurrentState;
        if (ShouldSuppressCompletion(current, islandEvent.SessionId))
        {
            logger.LogInformation(
                "Suppressed completion popup for session {SessionId} because the session appears frontmost.",
                islandEvent.SessionId);
            return current;
        }

        if (HasBlockingPrompt(current) || current.Surface.Kind is IslandSurfaceKind.CompletionCard)
        {
            completionQueue.Enqueue(islandEvent);
            logger.LogInformation(
                "Queued completion for session {SessionId}; queue depth is {QueueDepth}.",
                islandEvent.SessionId,
                completionQueue.Count);
            return current;
        }

        return store.Apply(islandEvent);
    }

    private IslandViewState ApplyAndDrainCompletionQueue(IslandEvent islandEvent)
    {
        var state = store.Apply(islandEvent);
        if (!CanShowQueuedCompletion(state))
        {
            return state;
        }

        var completion = completionQueue.Dequeue();
        logger.LogInformation(
            "Showing queued completion for session {SessionId}; remaining queue depth is {QueueDepth}.",
            completion.SessionId,
            completionQueue.Count);
        return store.Apply(completion);
    }

    private bool CanShowQueuedCompletion(IslandViewState state)
    {
        return ShouldAutoExpandCompletion
            && completionQueue.Count > 0
            && !HasBlockingPrompt(state)
            && state.Surface.Kind is not IslandSurfaceKind.CompletionCard;
    }

    private static bool HasBlockingPrompt(IslandViewState state)
    {
        return state.PendingApproval is not null || state.PendingQuestion is not null;
    }

    private bool ShouldAutoExpandCompletion => settingsService?.Current.Behavior.AutoExpandOnCompletion ?? true;

    private bool ShouldSuppressCompletion(IslandViewState state, string sessionId)
    {
        if (terminalVisibilityService is null || settingsService?.Current.Behavior.SmartSuppress != true)
        {
            return false;
        }

        if (!state.Sessions.TryGetValue(sessionId, out var session))
        {
            return false;
        }

        var target = new TerminalActivationTarget(
            sessionId,
            session.ProviderSessionId,
            session.Source,
            session.Cwd,
            session.DisplayName);
        return terminalVisibilityService.IsSessionVisible(target);
    }
}
