using CopilotIsland.App.Services.Interfaces;
using CopilotIsland.Core;
using Microsoft.Extensions.Logging;

namespace CopilotIsland.App.Services;

public sealed class BridgeEventDispatcher(
    IIslandStateService stateService,
    IPromptResponseService promptResponseService,
    IIslandSoundService soundService,
    ILogger<BridgeEventDispatcher> logger)
{
    public async Task<BridgeResponse> ProcessMessageAsync(BridgeMessage message, CancellationToken cancellationToken)
    {
        try
        {
            return message switch
            {
                EventBridgeMessage eventMessage => ProcessEventMessage(eventMessage),
                ApprovalRequestBridgeMessage approvalRequest => new ApprovalBridgeResponse(
                    await promptResponseService.RequestApprovalAsync(approvalRequest.Event, cancellationToken)),
                QuestionRequestBridgeMessage questionRequest => new QuestionBridgeResponse(
                    await promptResponseService.RequestQuestionAsync(questionRequest.Event, cancellationToken)),
                ApprovalResponseBridgeMessage approvalResponse => ProcessApprovalResponseMessage(approvalResponse),
                QuestionResponseBridgeMessage questionResponse => ProcessQuestionResponseMessage(questionResponse),
                _ => new ErrorBridgeResponse("Unsupported bridge message."),
            };
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Bridge request failed.");
            return new ErrorBridgeResponse(ex.Message);
        }
    }

    public void ApplyEvent(IslandEvent islandEvent)
    {
        stateService.Apply(islandEvent);
        soundService.HandleIslandEvent(islandEvent);
    }

    public async Task<string?> ProcessProviderPayloadAsync(
        string line,
        HookPayloadParseContext context,
        CancellationToken cancellationToken)
    {
        var islandEvent = HookPayloadParser.Parse(line, context);
        if (islandEvent is null)
        {
            return null;
        }

        switch (islandEvent)
        {
            case ApprovalRequestedEvent approval:
            {
                var response = await promptResponseService.RequestApprovalAsync(approval, cancellationToken);
                soundService.HandleIslandEvent(approval);
                return response.ProviderResponseJson;
            }
            case QuestionRequestedEvent question:
            {
                var response = await promptResponseService.RequestQuestionAsync(question, cancellationToken);
                soundService.HandleIslandEvent(question);
                return response.ProviderResponseJson;
            }
            default:
                ApplyEvent(islandEvent);
                return "{\"ok\":true}";
        }
    }

    private BridgeResponse ProcessEventMessage(EventBridgeMessage message)
    {
        ApplyEvent(message.Event);
        return new AcknowledgedBridgeResponse();
    }

    private BridgeResponse ProcessApprovalResponseMessage(ApprovalResponseBridgeMessage message)
    {
        return promptResponseService.ResolveApproval(message.SessionId, message.Decision)
            ? new AcknowledgedBridgeResponse()
            : new ErrorBridgeResponse($"No pending approval request for session '{message.SessionId}'.");
    }

    private BridgeResponse ProcessQuestionResponseMessage(QuestionResponseBridgeMessage message)
    {
        return promptResponseService.ResolveQuestion(
            message.SessionId,
            message.SelectedOptions,
            message.FreeText,
            message.Skipped)
            ? new AcknowledgedBridgeResponse()
            : new ErrorBridgeResponse($"No pending question request for session '{message.SessionId}'.");
    }
}
