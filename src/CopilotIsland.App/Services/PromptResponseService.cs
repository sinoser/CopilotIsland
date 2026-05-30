using System.Collections.Concurrent;
using CopilotIsland.App.Services.Interfaces;
using CopilotIsland.Core;
using Microsoft.Extensions.Logging;

namespace CopilotIsland.App.Services;

public sealed class PromptResponseService(
    IIslandStateService stateService,
    ILogger<PromptResponseService> logger) : IPromptResponseService
{
    private readonly ConcurrentDictionary<string, TaskCompletionSource<ApprovalResponseSnapshot>> approvalWaiters = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, TaskCompletionSource<QuestionResponseSnapshot>> questionWaiters = new(StringComparer.Ordinal);

    public async Task<ApprovalResponseSnapshot> RequestApprovalAsync(
        ApprovalRequestedEvent islandEvent,
        CancellationToken cancellationToken)
    {
        var sessionId = islandEvent.Approval.SessionId;
        var waiter = new TaskCompletionSource<ApprovalResponseSnapshot>(TaskCreationOptions.RunContinuationsAsynchronously);
        if (!approvalWaiters.TryAdd(sessionId, waiter))
        {
            throw new InvalidOperationException($"Approval request for session '{sessionId}' is already pending.");
        }

        using var registration = cancellationToken.Register(
            static state => ((TaskCompletionSource<ApprovalResponseSnapshot>)state!).TrySetCanceled(),
            waiter);

        try
        {
            stateService.Apply(islandEvent);
            return await waiter.Task.WaitAsync(cancellationToken);
        }
        finally
        {
            approvalWaiters.TryRemove(sessionId, out _);
        }
    }

    public async Task<QuestionResponseSnapshot> RequestQuestionAsync(
        QuestionRequestedEvent islandEvent,
        CancellationToken cancellationToken)
    {
        var sessionId = islandEvent.Question.SessionId;
        var waiter = new TaskCompletionSource<QuestionResponseSnapshot>(TaskCreationOptions.RunContinuationsAsynchronously);
        if (!questionWaiters.TryAdd(sessionId, waiter))
        {
            throw new InvalidOperationException($"Question request for session '{sessionId}' is already pending.");
        }

        using var registration = cancellationToken.Register(
            static state => ((TaskCompletionSource<QuestionResponseSnapshot>)state!).TrySetCanceled(),
            waiter);

        try
        {
            stateService.Apply(islandEvent);
            return await waiter.Task.WaitAsync(cancellationToken);
        }
        finally
        {
            questionWaiters.TryRemove(sessionId, out _);
        }
    }

    public bool ResolveApproval(string sessionId, ApprovalDecision decision)
    {
        if (!approvalWaiters.TryGetValue(sessionId, out var waiter))
        {
            logger.LogWarning("Ignored approval response for session {SessionId}; no approval request is pending.", sessionId);
            return false;
        }

        var response = PromptResponseFactory.CreateApproval(sessionId, decision);
        var resolved = waiter.TrySetResult(response);
        if (resolved)
        {
            stateService.Apply(new ApprovalResolvedEvent(sessionId));
        }

        return resolved;
    }

    public bool ResolveQuestion(string sessionId, IReadOnlyList<string> selectedOptions, string? freeText, bool skipped)
    {
        if (!questionWaiters.TryGetValue(sessionId, out var waiter))
        {
            logger.LogWarning("Ignored question response for session {SessionId}; no question request is pending.", sessionId);
            return false;
        }

        var response = PromptResponseFactory.CreateQuestion(sessionId, selectedOptions, freeText, skipped);
        var resolved = waiter.TrySetResult(response);
        if (resolved)
        {
            stateService.Apply(new QuestionResolvedEvent(sessionId));
        }

        return resolved;
    }
}

