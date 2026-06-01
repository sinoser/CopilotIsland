using System.IO;
using System.IO.Pipes;
using CopilotIsland.App.Services.Interfaces;
using CopilotIsland.Core;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace CopilotIsland.App.Services;

public sealed class IslandBridgeListenerService(
    BridgeEventDispatcher dispatcher,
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
            var response = await dispatcher.ProcessMessageAsync(message, cancellationToken);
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

        dispatcher.ApplyEvent(islandEvent);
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
