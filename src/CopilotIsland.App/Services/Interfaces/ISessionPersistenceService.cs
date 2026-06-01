namespace CopilotIsland.App.Services.Interfaces;

public interface ISessionPersistenceService
{
    SessionPersistenceSnapshot GetSnapshot();
}

public sealed record SessionPersistenceSnapshot(
    string Path,
    bool Exists,
    DateTimeOffset? LastSaveAt,
    int RestoredCount,
    string? LastError);
