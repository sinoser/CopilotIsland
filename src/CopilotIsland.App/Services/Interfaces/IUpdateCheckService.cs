namespace CopilotIsland.App.Services.Interfaces;

public interface IUpdateCheckService
{
    string Check();

    UpdateCheckSnapshot GetSnapshot();
}

public sealed record UpdateCheckSnapshot(
    string Status,
    string Message,
    string CurrentVersion,
    string? LatestVersion,
    string? LatestUrl,
    bool UpdateAvailable,
    DateTimeOffset? CheckedAt,
    string FeedUrl,
    string Repository,
    bool IncludePrerelease);
