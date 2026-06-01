namespace CopilotIsland.App.Services.Interfaces;

public interface ISessionDiscoveryService
{
    IReadOnlyList<SessionDiscoverySnapshot> GetSnapshots();

    void Rescan();
}

public sealed record SessionDiscoverySnapshot(
    string Source,
    string RootPath,
    string TranscriptPath,
    string SessionId,
    string? Model,
    int RecentMessageCount,
    DateTimeOffset LastWriteUtc,
    DateTimeOffset LastAppliedAt,
    string Status);
