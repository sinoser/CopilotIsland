using System.IO;
using System.Net;
using System.Net.Sockets;
using CopilotIsland.Core;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace CopilotIsland.App.Services;

public sealed class RemoteHookRelayService(
    BridgeEventDispatcher dispatcher,
    ILogger<RemoteHookRelayService> logger) : BackgroundService
{
    public const int ListenPort = RemoteHookInstallerPlanner.DefaultRemoteHookPort;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        TcpListener listener;
        try
        {
            listener = new TcpListener(IPAddress.Loopback, ListenPort);
            listener.Start();
        }
        catch (SocketException ex)
        {
            logger.LogWarning(ex, "Remote hook relay could not bind to 127.0.0.1:{Port}.", ListenPort);
            return;
        }

        logger.LogInformation("Remote hook relay listening on 127.0.0.1:{Port}.", ListenPort);
        using var registration = stoppingToken.Register(listener.Stop);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var client = await listener.AcceptTcpClientAsync(stoppingToken);
                _ = ProcessClientAsync(client, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (SocketException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Remote hook relay failed while accepting a client.");
            }
        }
    }

    private async Task ProcessClientAsync(TcpClient client, CancellationToken stoppingToken)
    {
        using var clientLease = client;
        await using var stream = client.GetStream();
        using var reader = new StreamReader(stream, leaveOpen: true);
        await using var writer = new StreamWriter(stream, leaveOpen: true) { AutoFlush = true };

        try
        {
            var line = await reader.ReadLineAsync(stoppingToken);
            if (string.IsNullOrWhiteSpace(line))
            {
                return;
            }

            var response = await dispatcher.ProcessProviderPayloadAsync(
                line.TrimStart('\uFEFF'),
                new HookPayloadParseContext("remote"),
                stoppingToken);
            await writer.WriteLineAsync(response ?? "{\"error\":\"unrecognized remote hook payload\"}");
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Remote hook relay ignored an invalid client payload.");
            await writer.WriteLineAsync("{\"error\":\"remote hook relay failed\"}");
        }
    }
}
