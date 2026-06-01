using CopilotIsland.App.Services;
using CopilotIsland.App.Services.Interfaces;
using CopilotIsland.App.Settings;
using CopilotIsland.Core;
using Microsoft.Extensions.Logging.Abstractions;

namespace CopilotIsland.App.Tests;

public sealed class RemoteMonitoringServiceTests
{
    [Fact]
    public async Task StartAsync_WithInvalidAutoConnectHost_RecordsInvalidConnection()
    {
        var service = CreateService(new CopilotIslandSettings
        {
            Remote = new RemoteSettings
            {
                AutoConnectEnabled = true,
                Hosts =
                [
                    new RemoteHostSettings
                    {
                        Id = "invalid",
                        Name = "Invalid",
                        Host = "",
                        User = "",
                        AutoConnect = true,
                    },
                ],
            },
        });

        await service.StartAsync(CancellationToken.None);

        var connection = Assert.Single(service.GetConnections());
        Assert.Equal("invalid", connection.HostId);
        Assert.Equal("invalid", connection.Status);
        Assert.Equal("Remote host and user are required before starting an SSH forward.", connection.LastMessage);
        Assert.Null(connection.CommandLine);
        Assert.Null(connection.StartedAt);
    }

    [Fact]
    public void InstallHooks_WithMissingHost_RecordsMissingInstallReport()
    {
        var service = CreateService(new CopilotIslandSettings());

        service.InstallHooks("missing-host");

        var report = Assert.Single(service.GetInstallReports());
        Assert.Equal("missing-host", report.HostId);
        Assert.Equal("missing", report.Status);
        Assert.Equal("Remote host is not configured.", report.Message);
        Assert.NotNull(report.UpdatedAt);
    }

    [Fact]
    public async Task StopAsync_RemovesConnectionSnapshots()
    {
        var service = CreateService(new CopilotIslandSettings
        {
            Remote = new RemoteSettings
            {
                AutoConnectEnabled = true,
                Hosts =
                [
                    new RemoteHostSettings
                    {
                        Id = "invalid",
                        Host = "",
                        User = "",
                        AutoConnect = true,
                    },
                ],
            },
        });
        await service.StartAsync(CancellationToken.None);

        await service.StopAsync(CancellationToken.None);

        Assert.Empty(service.GetConnections());
    }

    private static RemoteMonitoringService CreateService(CopilotIslandSettings settings)
    {
        return new RemoteMonitoringService(
            new FixedSettingsService(settings),
            new FixedIslandStateService(DesignTimeIslandState.Create(IslandSurfaceKind.SessionList)),
            NullLogger<RemoteMonitoringService>.Instance);
    }

    private sealed class FixedSettingsService(CopilotIslandSettings settings) : ISettingsService
    {
        public event EventHandler<CopilotIslandSettings>? SettingsChanged;

        public CopilotIslandSettings Current { get; private set; } = settings;

        public CopilotIslandSettings Update(Func<CopilotIslandSettings, CopilotIslandSettings> update)
        {
            Current = update(Current);
            SettingsChanged?.Invoke(this, Current);
            return Current;
        }
    }

    private sealed class FixedIslandStateService(IslandViewState state) : IIslandStateService
    {
        public event EventHandler<IslandViewState>? StateChanged;

        public IslandViewState Current { get; private set; } = state;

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
