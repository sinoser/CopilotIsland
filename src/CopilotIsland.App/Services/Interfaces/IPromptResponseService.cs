using CopilotIsland.Core;

namespace CopilotIsland.App.Services.Interfaces;

public interface IPromptResponseService
{
    Task<ApprovalResponseSnapshot> RequestApprovalAsync(
        ApprovalRequestedEvent islandEvent,
        CancellationToken cancellationToken);

    Task<QuestionResponseSnapshot> RequestQuestionAsync(
        QuestionRequestedEvent islandEvent,
        CancellationToken cancellationToken);

    bool ResolveApproval(string sessionId, ApprovalDecision decision);

    bool ResolveQuestion(string sessionId, IReadOnlyList<string> selectedOptions, string? freeText, bool skipped);
}

