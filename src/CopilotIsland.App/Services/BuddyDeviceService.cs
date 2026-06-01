using CopilotIsland.App.Services.Interfaces;
using CopilotIsland.App.Settings;
using CopilotIsland.Core;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace CopilotIsland.App.Services;

public sealed class BuddyDeviceService(
    ISettingsService settingsService,
    IIslandStateService stateService,
    IApplicationCommandService commandService,
    IBuddyTransport transport,
    ILogger<BuddyDeviceService> logger) : IBuddyDeviceService, IHostedService
{
    private const int RecentFrameLimit = 100;

    private readonly object gate = new();
    private readonly Queue<BuddyFrameSnapshot> recentFrames = new();
    private BuddyDeviceSnapshot snapshot = new(
        Enabled: false,
        Status: "disabled",
        SelectedDeviceId: null,
        SelectedDeviceName: null,
        LastPublishedAt: null,
        RecentFrameCount: 0,
        LastMessage: null,
        Transport: null);

    public Task StartAsync(CancellationToken cancellationToken)
    {
        settingsService.SettingsChanged += OnSettingsChanged;
        stateService.StateChanged += OnStateChanged;
        PublishCurrentState();
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        settingsService.SettingsChanged -= OnSettingsChanged;
        stateService.StateChanged -= OnStateChanged;
        transport.Close();
        return Task.CompletedTask;
    }

    public BuddyDeviceSnapshot GetSnapshot()
    {
        lock (gate)
        {
            return snapshot;
        }
    }

    public IReadOnlyList<BuddyFrameSnapshot> GetRecentFrames()
    {
        lock (gate)
        {
            return recentFrames.ToArray();
        }
    }

    public void PublishCurrentState()
    {
        var settings = settingsService.Current.Buddy;
        if (!settings.Enabled)
        {
            transport.Close();
            UpdateSnapshot(settings, "disabled", "Buddy sync is disabled.", publishedAt: null);
            return;
        }

        transport.Configure(settings);
        var state = stateService.GetCurrentState();
        var frames = BuildFrames(settings, state);
        foreach (var frame in frames)
        {
            AddFrame(frame);
            transport.WriteFrame(frame);
        }

        var message = frames.Count == 0
            ? "No active session to publish."
            : $"Published {frames.Count} Buddy frame(s).";
        UpdateSnapshot(settings, frames.Count == 0 ? "idle" : "ready", message, DateTimeOffset.UtcNow);
        logger.LogDebug("{BuddyMessage}", message);
    }

    public void HandleUplink(byte[] payload)
    {
        var uplink = BuddyProtocol.DecodeUplink(payload);
        switch (uplink)
        {
            case BuddyUplinkEvent.CommandEvent { Command: BuddyControlCommand.ApproveCurrentPermission }:
                commandService.Execute(ShortcutAction.Approve);
                UpdateLastMessage("Buddy requested approval.");
                break;
            case BuddyUplinkEvent.CommandEvent { Command: BuddyControlCommand.DenyCurrentPermission }:
                commandService.Execute(ShortcutAction.Deny);
                UpdateLastMessage("Buddy requested denial.");
                break;
            case BuddyUplinkEvent.CommandEvent { Command: BuddyControlCommand.SkipCurrentQuestion }:
                commandService.Execute(ShortcutAction.SkipQuestion);
                UpdateLastMessage("Buddy requested question skip.");
                break;
            case BuddyUplinkEvent.FocusEvent focus:
                UpdateLastMessage($"Buddy focused mascot {focus.Mascot}.");
                break;
            case BuddyUplinkEvent.PairResponseEvent pair:
                UpdateLastMessage($"Buddy pair response: {pair.Response}.");
                break;
            default:
                UpdateLastMessage("Ignored unknown Buddy uplink payload.");
                break;
        }
    }

    private void OnSettingsChanged(object? sender, CopilotIslandSettings settings)
    {
        PublishCurrentState();
    }

    private void OnStateChanged(object? sender, IslandViewState state)
    {
        PublishCurrentState();
    }

    private IReadOnlyList<BuddyFrameSnapshot> BuildFrames(BuddySettings settings, IslandViewState state)
    {
        var now = DateTimeOffset.UtcNow;
        var frames = new List<BuddyFrameSnapshot>
        {
            new(now, "brightness", BuddyProtocol.EncodeBrightness(settings.ScreenBrightnessPercent)),
            new(now, "orientation", BuddyProtocol.EncodeOrientation(ParseOrientation(settings.ScreenOrientation))),
            new(now, "stats", BuddyProtocol.EncodeStats(
                activeSessionCount: string.IsNullOrWhiteSpace(state.ActiveSessionId) ? 0 : 1,
                totalSessionCount: state.Sessions.Count,
                toolCallCount: state.Sessions.Values.Sum(session => session.ToolHistory.Count),
                sessionDurationMinutes: 0)),
        };

        var session = SelectSession(state);
        if (session is null)
        {
            return frames;
        }

        var mascot = BuddyProtocol.EncodeMascotFrame(session.Source, session.Status, session.CurrentTool);
        if (mascot is not null)
        {
            frames.Add(new BuddyFrameSnapshot(now, "mascot", mascot));
        }

        frames.Add(new BuddyFrameSnapshot(now, "workspace", BuddyProtocol.EncodeWorkspace(session.DisplayName)));
        frames.Add(new BuddyFrameSnapshot(now, "model", BuddyProtocol.EncodeModel(session.Model)));
        frames.Add(new BuddyFrameSnapshot(now, "subagents", BuddyProtocol.EncodeSubagentCount(0)));
        frames.Add(new BuddyFrameSnapshot(
            now,
            "stats",
            BuddyProtocol.EncodeStats(
                activeSessionCount: string.IsNullOrWhiteSpace(state.ActiveSessionId) ? 0 : 1,
                totalSessionCount: state.Sessions.Count,
                toolCallCount: session.ToolHistory.Count,
                sessionDurationMinutes: SessionAgeMinutes(session))));

        AddRecentMessageFrames(frames, now, session);
        AddToolHistoryFrames(frames, now, session);
        AddEventFrame(frames, now, session);
        return frames;
    }

    private static SessionSnapshot? SelectSession(IslandViewState state)
    {
        var sessionId = state.Surface.SessionId ?? state.ActiveSessionId;
        if (!string.IsNullOrWhiteSpace(sessionId) && state.Sessions.TryGetValue(sessionId, out var session))
        {
            return session;
        }

        return state.Sessions.Values
            .OrderByDescending(session => session.LastActivity)
            .FirstOrDefault();
    }

    private static void AddRecentMessageFrames(
        List<BuddyFrameSnapshot> frames,
        DateTimeOffset now,
        SessionSnapshot session)
    {
        var messages = session.RecentMessages.TakeLast(2).ToArray();
        for (var index = 0; index < messages.Length; index++)
        {
            frames.Add(new BuddyFrameSnapshot(
                now,
                "message",
                BuddyProtocol.EncodeMessagePreview(
                    index + 1,
                    messages.Length,
                    messages[index].IsUser,
                    messages[index].Text)));
        }
    }

    private static void AddToolHistoryFrames(
        List<BuddyFrameSnapshot> frames,
        DateTimeOffset now,
        SessionSnapshot session)
    {
        var history = session.ToolHistory.TakeLast(3).ToArray();
        if (history.Length == 0)
        {
            frames.Add(new BuddyFrameSnapshot(now, "tool-clear", BuddyProtocol.EncodeToolHistoryClear()));
            return;
        }

        for (var index = 0; index < history.Length; index++)
        {
            frames.Add(new BuddyFrameSnapshot(
                now,
                "tool",
                BuddyProtocol.EncodeToolHistory(index + 1, history[index].Success, history[index].Tool)));
        }
    }

    private static void AddEventFrame(
        List<BuddyFrameSnapshot> frames,
        DateTimeOffset now,
        SessionSnapshot session)
    {
        var eventId = session.Status switch
        {
            AgentStatus.Running or AgentStatus.Processing => BuddyEventId.Start,
            AgentStatus.WaitingApproval or AgentStatus.WaitingQuestion => BuddyEventId.Approval,
            AgentStatus.Idle => BuddyEventId.Complete,
            _ => BuddyEventId.Submit,
        };
        frames.Add(new BuddyFrameSnapshot(now, "event", BuddyProtocol.EncodeEvent(eventId)));
    }

    private void AddFrame(BuddyFrameSnapshot frame)
    {
        lock (gate)
        {
            recentFrames.Enqueue(frame);
            while (recentFrames.Count > RecentFrameLimit)
            {
                recentFrames.Dequeue();
            }
        }
    }

    private void UpdateSnapshot(
        BuddySettings settings,
        string status,
        string? message,
        DateTimeOffset? publishedAt)
    {
        lock (gate)
        {
            snapshot = new BuddyDeviceSnapshot(
                settings.Enabled,
                status,
                string.IsNullOrWhiteSpace(settings.SelectedBuddyIdentifier) ? null : settings.SelectedBuddyIdentifier,
                string.IsNullOrWhiteSpace(settings.SelectedBuddyName) ? null : settings.SelectedBuddyName,
                publishedAt,
                recentFrames.Count,
                message,
                transport.GetSnapshot());
        }
    }

    private void UpdateLastMessage(string message)
    {
        lock (gate)
        {
            snapshot = snapshot with { LastMessage = message };
        }

        logger.LogInformation("{BuddyMessage}", message);
    }

    private static BuddyScreenOrientation ParseOrientation(string orientation)
    {
        return orientation.Trim().Equals("down", StringComparison.OrdinalIgnoreCase)
            ? BuddyScreenOrientation.Down
            : BuddyScreenOrientation.Up;
    }

    private static int SessionAgeMinutes(SessionSnapshot session)
    {
        var duration = DateTimeOffset.Now - session.LastActivity;
        return duration < TimeSpan.Zero ? 0 : (int)Math.Round(duration.TotalMinutes);
    }
}
