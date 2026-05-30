using System.IO;
using System.IO.Pipes;
using CopilotIsland.App.Services.Interfaces;
using CopilotIsland.Core;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace CopilotIsland.App.Services;

public sealed class IslandBridgeListenerService(
    IIslandStateService stateService,
    IPromptResponseService promptResponseService,
    IIslandSoundService soundService,
    ILogger<IslandBridgeListenerService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation(
            "Island bridge listener started on pipe {PipeName}.",
            IslandBridgeDefaults.PipeName);

        while (!stoppingToken.IsCancellationRequested)
        {
            var pipe = new NamedPipeServerStream(
                IslandBridgeDefaults.PipeName,
                PipeDirection.InOut,
                maxNumberOfServerInstances: NamedPipeServerStream.MaxAllowedServerInstances,
                PipeTransmissionMode.Byte,
                PipeOptions.Asynchronous);

            try
            {
                await pipe.WaitForConnectionAsync(stoppingToken);
                _ = ProcessConnectionAsync(pipe, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                await pipe.DisposeAsync();
                break;
            }
            catch (Exception ex)
            {
                await pipe.DisposeAsync();
                logger.LogError(ex, "Island bridge listener failed while processing a client connection.");
            }
        }
    }

    private async Task ProcessConnectionAsync(NamedPipeServerStream pipe, CancellationToken stoppingToken)
    {
        await using (pipe)
        {
            try
            {
                await ReadEventsAsync(pipe, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Island bridge listener failed while processing a client connection.");
            }
        }
    }

    private async Task ReadEventsAsync(Stream stream, CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(stream, leaveOpen: true);

        while (!cancellationToken.IsCancellationRequested)
        {
            var line = await reader.ReadLineAsync(cancellationToken);
            if (line is null)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            try
            {
                await ProcessLineAsync(line, stream, cancellationToken);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Ignored invalid island event JSON from bridge.");
            }
        }
    }

    private async Task ProcessLineAsync(string line, Stream stream, CancellationToken cancellationToken)
    {
        if (TryDeserializeMessage(line, out var message))
        {
            var response = await ProcessMessageAsync(message, cancellationToken);
            await using var writer = new StreamWriter(stream, leaveOpen: true)
            {
                AutoFlush = true,
            };
            await writer.WriteLineAsync(BridgeMessageSerializer.SerializeResponse(response));
            return;
        }

        var islandEvent = IslandEventSerializer.Deserialize(line);
        if (islandEvent is null)
        {
            logger.LogWarning("Ignored empty island event from bridge.");
            return;
        }

        ApplyEvent(islandEvent);
    }

    private async Task<BridgeResponse> ProcessMessageAsync(BridgeMessage message, CancellationToken cancellationToken)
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

    private void ApplyEvent(IslandEvent islandEvent)
    {
        stateService.Apply(islandEvent);
        soundService.HandleIslandEvent(islandEvent);
    }

    private static bool TryDeserializeMessage(string line, out BridgeMessage message)
    {
        try
        {
            message = BridgeMessageSerializer.DeserializeMessage(line)!;
            return message is not null;
        }
        catch
        {
            message = null!;
            return false;
        }
    }
}
