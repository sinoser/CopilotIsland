using System.IO;
using System.IO.Compression;
using CopilotIsland.App.Services;
using CopilotIsland.App.Services.Interfaces;
using CopilotIsland.App.Settings;
using CopilotIsland.Core;
using Microsoft.Extensions.Logging.Abstractions;

namespace CopilotIsland.App.Tests;

public sealed class DiagnosticsExportServiceTests
{
    [Fact]
    public void Export_WritesDiagnosticsArchiveWithMetadataSettingsAndState()
    {
        var service = new DiagnosticsExportService(
            new FixedSettingsService(),
            new FixedIslandStateService(DesignTimeIslandState.Create(IslandSurfaceKind.ApprovalCard)),
            NullLogger<DiagnosticsExportService>.Instance);

        var path = service.Export();
        try
        {
            Assert.True(File.Exists(path));
            using var archive = ZipFile.OpenRead(path);
            Assert.NotNull(archive.GetEntry("metadata.json"));
            Assert.NotNull(archive.GetEntry("settings.json"));
            Assert.NotNull(archive.GetEntry("state.json"));
            Assert.NotNull(archive.GetEntry("ipc-status.json"));
            Assert.NotNull(archive.GetEntry("provider-configs.json"));
            Assert.NotNull(archive.GetEntry("hook-report.json"));
            Assert.NotNull(archive.GetEntry("logs.json"));
            Assert.NotNull(archive.GetEntry("remote-monitoring.json"));
            Assert.NotNull(archive.GetEntry("remote-hook-installs.json"));
            Assert.NotNull(archive.GetEntry("session-discovery.json"));
            Assert.NotNull(archive.GetEntry("session-persistence.json"));
            Assert.NotNull(archive.GetEntry("update-check.json"));
            Assert.NotNull(archive.GetEntry("buddy.json"));
        }
        finally
        {
            File.Delete(path);
        }
    }

    private sealed class FixedSettingsService : ISettingsService
    {
        public event EventHandler<CopilotIslandSettings>? SettingsChanged;

        public CopilotIslandSettings Current { get; private set; } = new();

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

        public IslandViewState GetCurrentState()
        {
            return state;
        }

        public IslandViewState Apply(IslandEvent islandEvent)
        {
            StateChanged?.Invoke(this, state);
            return state;
        }
    }
}
