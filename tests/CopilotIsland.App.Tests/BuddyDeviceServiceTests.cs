using CopilotIsland.App.Services;
using CopilotIsland.App.Services.Interfaces;
using CopilotIsland.App.Settings;
using CopilotIsland.Core;
using Microsoft.Extensions.Logging.Abstractions;

namespace CopilotIsland.App.Tests;

public sealed class BuddyDeviceServiceTests
{
    [Fact]
    public void PublishCurrentState_WhenDisabled_ClosesTransportAndSnapshotsDisabled()
    {
        var transport = new RecordingBuddyTransport();
        var service = CreateService(
            new CopilotIslandSettings { Buddy = new BuddySettings { Enabled = false } },
            DesignTimeIslandState.Create(IslandSurfaceKind.SessionList),
            transport: transport);

        service.PublishCurrentState();

        var snapshot = service.GetSnapshot();
        Assert.False(snapshot.Enabled);
        Assert.Equal("disabled", snapshot.Status);
        Assert.True(transport.CloseCalled);
        Assert.Empty(transport.WrittenFrames);
    }

    [Fact]
    public void PublishCurrentState_WhenEnabled_WritesStateFramesToTransport()
    {
        var transport = new RecordingBuddyTransport();
        var service = CreateService(
            new CopilotIslandSettings
            {
                Buddy = new BuddySettings
                {
                    Enabled = true,
                    ScreenBrightnessPercent = 85,
                    SelectedBuddyIdentifier = "file:C:\\temp\\buddy.hex",
                    SelectedBuddyName = "Desk Buddy",
                },
            },
            DesignTimeIslandState.Create(IslandSurfaceKind.SessionList),
            transport: transport);

        service.PublishCurrentState();

        var frameKinds = transport.WrittenFrames.Select(frame => frame.Kind).ToArray();
        Assert.Contains("brightness", frameKinds);
        Assert.Contains("orientation", frameKinds);
        Assert.Contains("stats", frameKinds);
        Assert.Contains("mascot", frameKinds);
        Assert.Contains("workspace", frameKinds);
        Assert.Contains("model", frameKinds);
        Assert.Contains("event", frameKinds);
        Assert.Equal(transport.WrittenFrames.Count, service.GetRecentFrames().Count);

        var snapshot = service.GetSnapshot();
        Assert.True(snapshot.Enabled);
        Assert.Equal("ready", snapshot.Status);
        Assert.Equal("file:C:\\temp\\buddy.hex", snapshot.SelectedDeviceId);
        Assert.Equal("Desk Buddy", snapshot.SelectedDeviceName);
        Assert.Equal(transport.WrittenFrames.Count, snapshot.RecentFrameCount);
        Assert.NotNull(snapshot.LastPublishedAt);
        Assert.Equal(1, transport.ConfigureCalls);
    }

    [Fact]
    public void HandleUplink_RoutesControlCommandsThroughApplicationCommands()
    {
        var commands = new RecordingCommandService();
        var service = CreateService(
            new CopilotIslandSettings(),
            DesignTimeIslandState.Create(IslandSurfaceKind.QuestionCard),
            commands: commands);

        service.HandleUplink([(byte)BuddyControlCommand.ApproveCurrentPermission]);
        service.HandleUplink([(byte)BuddyControlCommand.DenyCurrentPermission]);
        service.HandleUplink([(byte)BuddyControlCommand.SkipCurrentQuestion]);

        Assert.Equal(
            [ShortcutAction.Approve, ShortcutAction.Deny, ShortcutAction.SkipQuestion],
            commands.ExecutedActions);
        Assert.Equal("Buddy requested question skip.", service.GetSnapshot().LastMessage);
    }

    private static BuddyDeviceService CreateService(
        CopilotIslandSettings settings,
        IslandViewState state,
        RecordingBuddyTransport? transport = null,
        RecordingCommandService? commands = null)
    {
        return new BuddyDeviceService(
            new FixedSettingsService(settings),
            new FixedIslandStateService(state),
            commands ?? new RecordingCommandService(),
            transport ?? new RecordingBuddyTransport(),
            NullLogger<BuddyDeviceService>.Instance);
    }

    private sealed class RecordingBuddyTransport : IBuddyTransport
    {
        private BuddyTransportSnapshot snapshot = new("recording", null, null, null);

        public int ConfigureCalls { get; private set; }

        public bool CloseCalled { get; private set; }

        public List<BuddyFrameSnapshot> WrittenFrames { get; } = [];

        public BuddyTransportSnapshot GetSnapshot()
        {
            return snapshot;
        }

        public void Configure(BuddySettings settings)
        {
            ConfigureCalls++;
            snapshot = new BuddyTransportSnapshot("configured", settings.SelectedBuddyIdentifier, null, null);
        }

        public void WriteFrame(BuddyFrameSnapshot frame)
        {
            WrittenFrames.Add(frame);
            snapshot = snapshot with { LastWriteAt = frame.Timestamp };
        }

        public void Close()
        {
            CloseCalled = true;
            snapshot = new BuddyTransportSnapshot("closed", null, "closed", snapshot.LastWriteAt);
        }
    }

    private sealed class RecordingCommandService : IApplicationCommandService
    {
        public List<ShortcutAction> ExecutedActions { get; } = [];

        public void Execute(ShortcutAction action)
        {
            ExecutedActions.Add(action);
        }

        public void ResolveApproval(string sessionId, ApprovalDecision decision)
        {
        }

        public void ResolveQuestion(string sessionId, IReadOnlyList<string> selectedOptions, string? freeText, bool skipped)
        {
        }

        public void TogglePanel()
        {
        }

        public void ToggleSound()
        {
        }

        public void ShowSettings()
        {
        }

        public void ReinstallHooks()
        {
        }

        public void ExportDiagnostics()
        {
        }

        public void CheckForUpdates()
        {
        }

        public void Quit()
        {
        }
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
