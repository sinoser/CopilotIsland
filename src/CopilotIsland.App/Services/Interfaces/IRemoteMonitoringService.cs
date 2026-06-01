namespace CopilotIsland.App.Services.Interfaces;

public interface IRemoteMonitoringService
{
    IReadOnlyList<RemoteConnectionSnapshot> GetConnections();

    IReadOnlyList<RemoteHookInstallSnapshot> GetInstallReports();

    void ReconnectAll();

    void Disconnect(string hostId);

    void InstallHooks(string hostId);
}

public sealed record RemoteConnectionSnapshot(
    string HostId,
    string Name,
    string Host,
    int LocalPort,
    int RemotePort,
    string Status,
    string? CommandLine,
    string? LastMessage,
    int? LastExitCode,
    DateTimeOffset? StartedAt,
    string? LastInstallStatus = null,
    string? LastInstallMessage = null,
    DateTimeOffset? LastInstalledAt = null);

public sealed record RemoteHookInstallSnapshot(
    string HostId,
    string Status,
    string? Message,
    DateTimeOffset? UpdatedAt);
