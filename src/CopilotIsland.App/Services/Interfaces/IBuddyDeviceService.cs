using CopilotIsland.App.Settings;

namespace CopilotIsland.App.Services.Interfaces;

public interface IBuddyDeviceService
{
    BuddyDeviceSnapshot GetSnapshot();

    IReadOnlyList<BuddyFrameSnapshot> GetRecentFrames();

    void PublishCurrentState();

    void HandleUplink(byte[] payload);
}

public interface IBuddyTransport
{
    BuddyTransportSnapshot GetSnapshot();

    void Configure(BuddySettings settings);

    void WriteFrame(BuddyFrameSnapshot frame);

    void Close();
}

public sealed record BuddyDeviceSnapshot(
    bool Enabled,
    string Status,
    string? SelectedDeviceId,
    string? SelectedDeviceName,
    DateTimeOffset? LastPublishedAt,
    int RecentFrameCount,
    string? LastMessage,
    BuddyTransportSnapshot? Transport = null);

public sealed record BuddyFrameSnapshot(
    DateTimeOffset Timestamp,
    string Kind,
    byte[] Payload);

public sealed record BuddyTransportSnapshot(
    string Status,
    string? Target,
    string? LastMessage,
    DateTimeOffset? LastWriteAt);
