using System.IO;
using CopilotIsland.App.Services.Interfaces;
using CopilotIsland.App.Settings;
using CopilotIsland.Core;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace CopilotIsland.App.Services;

public sealed class SessionDiscoveryService(
    ISettingsService settingsService,
    IIslandStateService stateService,
    ILogger<SessionDiscoveryService> logger) : ISessionDiscoveryService, IHostedService, IDisposable
{
    private static readonly TimeSpan PeriodicScanInterval = TimeSpan.FromSeconds(20);
    private static readonly TimeSpan ActiveWriteWindow = TimeSpan.FromSeconds(90);
    private static readonly TimeSpan DiscoveryAgeWindow = TimeSpan.FromHours(24);
    private const int MaxFilesPerRoot = 80;

    private readonly object gate = new();
    private readonly SemaphoreSlim scanSignal = new(0, int.MaxValue);
    private readonly SemaphoreSlim scanLock = new(1, 1);
    private readonly List<FileSystemWatcher> watchers = [];
    private readonly Dictionary<string, AppliedTranscript> applied = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, SessionDiscoverySnapshot> snapshots = new(StringComparer.OrdinalIgnoreCase);
    private CancellationTokenSource? stopSource;
    private Task? loopTask;
    private int scanPending;

    public Task StartAsync(CancellationToken cancellationToken)
    {
        stopSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        settingsService.SettingsChanged += OnSettingsChanged;
        RebuildWatchers();
        loopTask = Task.Run(() => ScanLoopAsync(stopSource.Token), CancellationToken.None);
        QueueScan();
        return Task.CompletedTask;
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        settingsService.SettingsChanged -= OnSettingsChanged;
        stopSource?.Cancel();
        DisposeWatchers();
        if (loopTask is not null)
        {
            await Task.WhenAny(loopTask, Task.Delay(TimeSpan.FromSeconds(3), cancellationToken));
        }
    }

    public IReadOnlyList<SessionDiscoverySnapshot> GetSnapshots()
    {
        lock (gate)
        {
            return snapshots.Values
                .OrderByDescending(snapshot => snapshot.LastAppliedAt)
                .ToArray();
        }
    }

    public void Rescan()
    {
        QueueScan();
    }

    public void Dispose()
    {
        stopSource?.Cancel();
        stopSource?.Dispose();
        DisposeWatchers();
        scanSignal.Dispose();
        scanLock.Dispose();
    }

    private async Task ScanLoopAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                await scanSignal.WaitAsync(PeriodicScanInterval, cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                break;
            }

            Interlocked.Exchange(ref scanPending, 0);
            await ScanAllAsync(cancellationToken);
        }
    }

    private void OnSettingsChanged(object? sender, CopilotIslandSettings settings)
    {
        RebuildWatchers();
        QueueScan();
    }

    private void RebuildWatchers()
    {
        DisposeWatchers();
        foreach (var root in CreateRootCandidates(settingsService.Current).Where(candidate => Directory.Exists(candidate.RootPath)))
        {
            try
            {
                var watcher = new FileSystemWatcher(root.RootPath)
                {
                    IncludeSubdirectories = true,
                    Filter = "*.*",
                    NotifyFilter = NotifyFilters.FileName
                        | NotifyFilters.LastWrite
                        | NotifyFilters.Size
                        | NotifyFilters.CreationTime,
                    EnableRaisingEvents = true,
                };
                watcher.Changed += (_, _) => QueueScan();
                watcher.Created += (_, _) => QueueScan();
                watcher.Renamed += (_, _) => QueueScan();
                watcher.Deleted += (_, _) => QueueScan();
                watchers.Add(watcher);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                logger.LogDebug(ex, "Skipped session discovery watcher for {RootPath}.", root.RootPath);
            }
        }
    }

    private void DisposeWatchers()
    {
        foreach (var watcher in watchers)
        {
            watcher.Dispose();
        }

        watchers.Clear();
    }

    private void QueueScan()
    {
        if (Interlocked.Exchange(ref scanPending, 1) == 0)
        {
            scanSignal.Release();
        }
    }

    private async Task ScanAllAsync(CancellationToken cancellationToken)
    {
        if (!await scanLock.WaitAsync(0, cancellationToken))
        {
            return;
        }

        try
        {
            foreach (var root in CreateRootCandidates(settingsService.Current))
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (!Directory.Exists(root.RootPath))
                {
                    continue;
                }

                foreach (var file in EnumerateTranscriptFiles(root.RootPath))
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    ApplyTranscript(root, file);
                }
            }
        }
        finally
        {
            scanLock.Release();
        }
    }

    private void ApplyTranscript(SessionDiscoveryRoot root, FileInfo file)
    {
        var lastWriteUtc = new DateTimeOffset(DateTime.SpecifyKind(file.LastWriteTimeUtc, DateTimeKind.Utc));
        if (file.Length <= 0 || DateTimeOffset.UtcNow - lastWriteUtc > DiscoveryAgeWindow)
        {
            return;
        }

        var key = file.FullName;
        lock (gate)
        {
            if (applied.TryGetValue(key, out var previous)
                && previous.Length == file.Length
                && previous.LastWriteUtc == lastWriteUtc)
            {
                return;
            }
        }

        TranscriptSnapshot transcript;
        try
        {
            transcript = TranscriptReader.ReadFileTail(file.FullName, root.Source);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return;
        }

        if (!transcript.HasContent)
        {
            return;
        }

        var normalizedSource = SourceRegistry.Normalize(root.Source) ?? root.Source;
        var sessionId = StableSessionId(normalizedSource, file.FullName);
        var status = DateTimeOffset.UtcNow - lastWriteUtc <= ActiveWriteWindow
            ? AgentStatus.Processing
            : AgentStatus.Idle;
        var session = new SessionSnapshot
        {
            Source = normalizedSource,
            Status = status,
            Cwd = InferWorkspace(root.RootPath, file.FullName),
            Model = transcript.Model,
            ProviderSessionId = sessionId,
            SessionTitle = Path.GetFileNameWithoutExtension(file.Name),
            LastUserPrompt = transcript.LastUserPrompt,
            LastAssistantMessage = transcript.LastAssistantMessage,
            RecentMessages = transcript.RecentMessages,
            LastActivity = lastWriteUtc,
        };
        stateService.Apply(new SessionUpdatedEvent(sessionId, session, Activate: false)
        {
            Timestamp = lastWriteUtc,
        });

        var snapshot = new SessionDiscoverySnapshot(
            normalizedSource,
            root.RootPath,
            file.FullName,
            sessionId,
            transcript.Model,
            transcript.RecentMessages.Count,
            lastWriteUtc,
            DateTimeOffset.UtcNow,
            status.ToString());

        lock (gate)
        {
            applied[key] = new AppliedTranscript(file.Length, lastWriteUtc);
            snapshots[key] = snapshot;
        }
    }

    private static IEnumerable<FileInfo> EnumerateTranscriptFiles(string root)
    {
        try
        {
            return Directory.EnumerateFiles(root, "*.*", SearchOption.AllDirectories)
                .Select(path => new FileInfo(path))
                .Where(file => IsTranscriptFile(file.Name))
                .OrderByDescending(file => file.LastWriteTimeUtc)
                .Take(MaxFilesPerRoot)
                .ToArray();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }

    private static bool IsTranscriptFile(string name)
    {
        var extension = Path.GetExtension(name);
        return extension.Equals(".jsonl", StringComparison.OrdinalIgnoreCase)
            || extension.Equals(".ndjson", StringComparison.OrdinalIgnoreCase)
            || extension.Equals(".json", StringComparison.OrdinalIgnoreCase)
            || extension.Equals(".log", StringComparison.OrdinalIgnoreCase);
    }

    private static IReadOnlyList<SessionDiscoveryRoot> CreateRootCandidates(CopilotIslandSettings settings)
    {
        var enabled = new HashSet<string>(
            settings.Hooks.EnabledSources.Select(source => SourceRegistry.Normalize(source) ?? source),
            StringComparer.OrdinalIgnoreCase);
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        var documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        var codexHome = ResolveCodexHome(home);

        var candidates = new List<SessionDiscoveryRoot>
        {
            new("claude", Path.Combine(home, ".claude", "projects")),
            new("codex", Path.Combine(codexHome, "sessions")),
            new("gemini", Path.Combine(home, ".gemini", "tmp")),
            new("qoder", Path.Combine(home, ".qoder", "projects")),
            new("codebuddy", Path.Combine(home, ".codebuddy", "projects")),
            new("droid", Path.Combine(home, ".factory", "sessions")),
            new("cursor", Path.Combine(home, ".cursor", "projects")),
            new("copilot", Path.Combine(home, ".copilot", "session-state")),
            new("opencode", Path.Combine(home, ".local", "share", "opencode")),
            new("opencode", Path.Combine(localAppData, "opencode")),
            new("opencode", Path.Combine(appData, "opencode")),
            new("kimi", Path.Combine(home, ".kimi", "sessions")),
            new("cline", Path.Combine(documents, "Cline", "Tasks")),
            new("cline", Path.Combine(documents, "Cline", "State")),
        };

        return candidates
            .Where(candidate => enabled.Contains(candidate.Source))
            .GroupBy(candidate => candidate.RootPath, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .ToArray();
    }

    private static string? InferWorkspace(string root, string path)
    {
        var relative = Path.GetRelativePath(root, path);
        var first = relative.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            .FirstOrDefault(part => !string.IsNullOrWhiteSpace(part));
        if (string.IsNullOrWhiteSpace(first) || first.Equals(Path.GetFileName(path), StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return first.Replace("__", Path.DirectorySeparatorChar.ToString(), StringComparison.Ordinal)
            .Replace("--", Path.DirectorySeparatorChar.ToString(), StringComparison.Ordinal);
    }

    private static string StableSessionId(string source, string path)
    {
        var hash = 2166136261u;
        foreach (var character in path.ToUpperInvariant())
        {
            hash ^= character;
            hash *= 16777619;
        }

        var stem = Path.GetFileNameWithoutExtension(path);
        var cleanStem = new string(stem.Where(character => char.IsLetterOrDigit(character) || character is '-' or '_').ToArray());
        if (cleanStem.Length > 32)
        {
            cleanStem = cleanStem[..32];
        }

        return string.IsNullOrWhiteSpace(cleanStem)
            ? $"{source}-{hash:x8}"
            : $"{source}-{cleanStem}-{hash:x8}";
    }

    private static string ResolveCodexHome(string home)
    {
        var raw = Environment.GetEnvironmentVariable("CODEX_HOME");
        if (string.IsNullOrWhiteSpace(raw))
        {
            return Path.Combine(home, ".codex");
        }

        if (raw == "~")
        {
            return home;
        }

        if (raw.StartsWith("~/", StringComparison.Ordinal) ||
            raw.StartsWith(@"~\", StringComparison.Ordinal))
        {
            return Path.Combine(home, raw[2..]);
        }

        return raw;
    }

    private sealed record SessionDiscoveryRoot(string Source, string RootPath);

    private sealed record AppliedTranscript(long Length, DateTimeOffset LastWriteUtc);
}
