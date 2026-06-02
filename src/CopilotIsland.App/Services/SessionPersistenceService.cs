using System.IO;
using System.Text.Json;
using CopilotIsland.App.Services.Interfaces;
using CopilotIsland.Core;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace CopilotIsland.App.Services;

public sealed class SessionPersistenceService(
    IIslandStateService stateService,
    ISettingsService settingsService,
    IConfiguration configuration,
    ILogger<SessionPersistenceService> logger) : ISessionPersistenceService, IHostedService, IDisposable
{
    private const string SurfaceConfigurationKey = "COPILOTISLAND_SURFACE";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
    };

    private readonly object gate = new();
    private Timer? saveTimer;
    private SessionPersistenceSnapshot snapshot = new(
        PersistencePath,
        File.Exists(PersistencePath),
        LastSaveAt: null,
        RestoredCount: 0,
        LastError: null);

    private static string PersistencePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "CopilotIsland",
        "sessions.json");

    public Task StartAsync(CancellationToken cancellationToken)
    {
        var restored = HasExplicitSurfaceFixture ? 0 : RestoreSessions();
        lock (gate)
        {
            snapshot = snapshot with
            {
                Exists = File.Exists(PersistencePath),
                RestoredCount = restored,
            };
        }

        stateService.StateChanged += OnStateChanged;
        if (HasExplicitSurfaceFixture)
        {
            logger.LogInformation(
                "Skipped persisted session restore because {ConfigurationKey} is set.",
                SurfaceConfigurationKey);
        }

        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        stateService.StateChanged -= OnStateChanged;
        lock (gate)
        {
            saveTimer?.Dispose();
            saveTimer = null;
        }

        SaveNow();
        return Task.CompletedTask;
    }

    public SessionPersistenceSnapshot GetSnapshot()
    {
        lock (gate)
        {
            return snapshot;
        }
    }

    public void Dispose()
    {
        lock (gate)
        {
            saveTimer?.Dispose();
            saveTimer = null;
        }
    }

    private void OnStateChanged(object? sender, IslandViewState state)
    {
        lock (gate)
        {
            saveTimer?.Dispose();
            saveTimer = new Timer(_ => SaveNow(), null, TimeSpan.FromSeconds(2), Timeout.InfiniteTimeSpan);
        }
    }

    private bool HasExplicitSurfaceFixture =>
        !string.IsNullOrWhiteSpace(configuration[SurfaceConfigurationKey]);

    private int RestoreSessions()
    {
        if (!File.Exists(PersistencePath))
        {
            return 0;
        }

        try
        {
            var persisted = JsonSerializer.Deserialize<PersistedIslandSessions>(
                File.ReadAllText(PersistencePath),
                JsonOptions);
            if (persisted is null)
            {
                return 0;
            }

            var cutoff = DateTimeOffset.UtcNow.AddMinutes(-Math.Max(1, settingsService.Current.Behavior.SessionTimeoutMinutes));
            var restored = 0;
            foreach (var item in persisted.Sessions)
            {
                if (item.Session.LastActivity < cutoff || IsDesignFixtureSession(item.SessionId, item.Session))
                {
                    continue;
                }

                stateService.Apply(new SessionUpdatedEvent(
                    item.SessionId,
                    item.Session,
                    Activate: item.SessionId == persisted.ActiveSessionId)
                {
                    Timestamp = item.Session.LastActivity,
                });
                restored++;
            }

            logger.LogInformation("Restored {SessionCount} persisted session(s).", restored);
            return restored;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            lock (gate)
            {
                snapshot = snapshot with { LastError = ex.Message };
            }

            logger.LogWarning(ex, "Failed to restore persisted CopilotIsland sessions.");
            return 0;
        }
    }

    private void SaveNow()
    {
        try
        {
            var state = stateService.GetCurrentState();
            var sessions = state.Sessions
                .Where(pair => !IsDesignFixtureSession(pair.Key, pair.Value))
                .Select(pair => new PersistedSession(pair.Key, pair.Value))
                .ToArray();
            var persisted = new PersistedIslandSessions(
                DateTimeOffset.UtcNow,
                state.ActiveSessionId,
                sessions);

            Directory.CreateDirectory(Path.GetDirectoryName(PersistencePath)!);
            File.WriteAllText(PersistencePath, JsonSerializer.Serialize(persisted, JsonOptions));

            lock (gate)
            {
                snapshot = snapshot with
                {
                    Exists = true,
                    LastSaveAt = persisted.SavedAt,
                    LastError = null,
                };
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            lock (gate)
            {
                snapshot = snapshot with { LastError = ex.Message };
            }

            logger.LogWarning(ex, "Failed to persist CopilotIsland sessions.");
        }
    }

    private static bool IsDesignFixtureSession(string sessionId, SessionSnapshot session)
    {
        return (sessionId is "claude-main" or "codex-review" or "gemini-docs" or "qoder-question")
            && session.Cwd is not null
            && session.Cwd.Contains("CopilotIsland", StringComparison.OrdinalIgnoreCase);
    }

    private sealed record PersistedIslandSessions(
        DateTimeOffset SavedAt,
        string? ActiveSessionId,
        IReadOnlyList<PersistedSession> Sessions);

    private sealed record PersistedSession(string SessionId, SessionSnapshot Session);
}
