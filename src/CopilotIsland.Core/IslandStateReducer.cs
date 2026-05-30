namespace CopilotIsland.Core;

public static class IslandStateReducer
{
    public static IslandViewState Apply(IslandViewState state, IslandEvent islandEvent)
    {
        return islandEvent switch
        {
            SessionUpdatedEvent sessionUpdated => ApplySessionUpdated(state, sessionUpdated),
            SessionRemovedEvent sessionRemoved => ApplySessionRemoved(state, sessionRemoved),
            SurfaceChangedEvent surfaceChanged => ApplySurfaceChanged(state, surfaceChanged),
            ApprovalRequestedEvent approvalRequested => ApplyApprovalRequested(state, approvalRequested),
            ApprovalResolvedEvent approvalResolved => ApplyApprovalResolved(state, approvalResolved),
            QuestionRequestedEvent questionRequested => ApplyQuestionRequested(state, questionRequested),
            QuestionResolvedEvent questionResolved => ApplyQuestionResolved(state, questionResolved),
            SessionCompletedEvent sessionCompleted => ApplySessionCompleted(state, sessionCompleted),
            _ => state,
        };
    }

    private static IslandViewState ApplySessionUpdated(IslandViewState state, SessionUpdatedEvent islandEvent)
    {
        var sessions = CopySessions(state);
        sessions[islandEvent.SessionId] = islandEvent.Session with
        {
            ProviderSessionId = islandEvent.Session.ProviderSessionId ?? islandEvent.SessionId,
            LastActivity = islandEvent.Session.LastActivity == default
                ? islandEvent.Timestamp
                : islandEvent.Session.LastActivity,
        };

        return state with
        {
            Sessions = sessions,
            ActiveSessionId = islandEvent.Activate ? islandEvent.SessionId : state.ActiveSessionId,
            Surface = state.Surface.Kind is IslandSurfaceKind.Idle
                ? IslandSurface.SessionList
                : state.Surface,
        };
    }

    private static IslandViewState ApplySessionRemoved(IslandViewState state, SessionRemovedEvent islandEvent)
    {
        var sessions = CopySessions(state);
        sessions.Remove(islandEvent.SessionId);

        var activeSessionId = state.ActiveSessionId == islandEvent.SessionId
            ? sessions.Keys.FirstOrDefault()
            : state.ActiveSessionId;

        return state with
        {
            Sessions = sessions,
            ActiveSessionId = activeSessionId,
            Surface = sessions.Count == 0 ? IslandSurface.Idle : state.Surface,
            PendingApproval = state.PendingApproval?.SessionId == islandEvent.SessionId ? null : state.PendingApproval,
            PendingQuestion = state.PendingQuestion?.SessionId == islandEvent.SessionId ? null : state.PendingQuestion,
            CompletedSessionId = state.CompletedSessionId == islandEvent.SessionId ? null : state.CompletedSessionId,
        };
    }

    private static IslandViewState ApplySurfaceChanged(IslandViewState state, SurfaceChangedEvent islandEvent)
    {
        return state with
        {
            Surface = islandEvent.Surface,
            ActiveSessionId = islandEvent.ActiveSessionId ?? state.ActiveSessionId,
        };
    }

    private static IslandViewState ApplyApprovalRequested(IslandViewState state, ApprovalRequestedEvent islandEvent)
    {
        return state with
        {
            Surface = IslandSurface.ApprovalCard(islandEvent.Approval.SessionId),
            ActiveSessionId = islandEvent.Approval.SessionId,
            PendingApproval = islandEvent.Approval,
        };
    }

    private static IslandViewState ApplyApprovalResolved(IslandViewState state, ApprovalResolvedEvent islandEvent)
    {
        return state with
        {
            PendingApproval = state.PendingApproval?.SessionId == islandEvent.SessionId ? null : state.PendingApproval,
            Surface = IslandSurface.SessionList,
        };
    }

    private static IslandViewState ApplyQuestionRequested(IslandViewState state, QuestionRequestedEvent islandEvent)
    {
        return state with
        {
            Surface = IslandSurface.QuestionCard(islandEvent.Question.SessionId),
            ActiveSessionId = islandEvent.Question.SessionId,
            PendingQuestion = islandEvent.Question,
        };
    }

    private static IslandViewState ApplyQuestionResolved(IslandViewState state, QuestionResolvedEvent islandEvent)
    {
        return state with
        {
            PendingQuestion = state.PendingQuestion?.SessionId == islandEvent.SessionId ? null : state.PendingQuestion,
            Surface = IslandSurface.SessionList,
        };
    }

    private static IslandViewState ApplySessionCompleted(IslandViewState state, SessionCompletedEvent islandEvent)
    {
        return state with
        {
            Surface = IslandSurface.CompletionCard(islandEvent.SessionId),
            ActiveSessionId = islandEvent.SessionId,
            CompletedSessionId = islandEvent.SessionId,
        };
    }

    private static Dictionary<string, SessionSnapshot> CopySessions(IslandViewState state)
    {
        return new Dictionary<string, SessionSnapshot>(state.Sessions, StringComparer.Ordinal);
    }
}
