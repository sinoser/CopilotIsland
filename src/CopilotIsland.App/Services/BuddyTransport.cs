using System.IO;
using System.Reflection;
using CopilotIsland.App.Services.Interfaces;
using CopilotIsland.App.Settings;
using Microsoft.Extensions.Logging;

namespace CopilotIsland.App.Services;

public sealed class BuddyTransport(ILogger<BuddyTransport> logger) : IBuddyTransport, IDisposable
{
    private readonly object gate = new();
    private object? serialPort;
    private Type? serialPortType;
    private string? activeTarget;
    private BuddyTransportSnapshot snapshot = new("not-selected", null, "No Buddy transport target is selected.", null);

    public BuddyTransportSnapshot GetSnapshot()
    {
        lock (gate)
        {
            return snapshot;
        }
    }

    public void Configure(BuddySettings settings)
    {
        lock (gate)
        {
            var target = NormalizeTarget(settings.SelectedBuddyIdentifier);
            if (string.IsNullOrWhiteSpace(target))
            {
                CloseLocked();
                snapshot = new BuddyTransportSnapshot(
                    "not-selected",
                    null,
                    "No Buddy transport target is selected.",
                    snapshot.LastWriteAt);
                return;
            }

            if (string.Equals(activeTarget, target, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            CloseLocked();
            activeTarget = target;
            snapshot = target.StartsWith("file:", StringComparison.OrdinalIgnoreCase)
                ? new BuddyTransportSnapshot("file", target, "Buddy frames will be appended to a file target.", null)
                : OpenSerialLocked(target);
        }
    }

    public void WriteFrame(BuddyFrameSnapshot frame)
    {
        lock (gate)
        {
            if (string.IsNullOrWhiteSpace(activeTarget))
            {
                return;
            }

            if (activeTarget.StartsWith("file:", StringComparison.OrdinalIgnoreCase))
            {
                WriteFileFrameLocked(activeTarget["file:".Length..], frame);
                return;
            }

            WriteSerialFrameLocked(frame);
        }
    }

    public void Close()
    {
        lock (gate)
        {
            CloseLocked();
            snapshot = new BuddyTransportSnapshot("closed", null, "Buddy transport closed.", snapshot.LastWriteAt);
        }
    }

    public void Dispose()
    {
        Close();
    }

    private BuddyTransportSnapshot OpenSerialLocked(string target)
    {
        serialPortType = Type.GetType("System.IO.Ports.SerialPort, System.IO.Ports", throwOnError: false);
        if (serialPortType is null)
        {
            return new BuddyTransportSnapshot(
                "unavailable",
                target,
                "System.IO.Ports is not available; use a file target or add the serial runtime package.",
                null);
        }

        try
        {
            serialPort = Activator.CreateInstance(serialPortType, target, 115200);
            serialPortType.GetProperty("NewLine")?.SetValue(serialPort, "\n");
            serialPortType.GetProperty("WriteTimeout")?.SetValue(serialPort, 1000);
            serialPortType.GetMethod("Open", BindingFlags.Instance | BindingFlags.Public)?.Invoke(serialPort, null);
            return new BuddyTransportSnapshot("serial", target, "Serial Buddy transport opened.", null);
        }
        catch (Exception ex)
        {
            CloseLocked();
            logger.LogWarning(ex, "Failed to open Buddy serial transport {BuddyTarget}.", target);
            return new BuddyTransportSnapshot("failed", target, ex.GetBaseException().Message, null);
        }
    }

    private void WriteSerialFrameLocked(BuddyFrameSnapshot frame)
    {
        if (serialPort is null || serialPortType is null)
        {
            return;
        }

        try
        {
            var write = serialPortType.GetMethod(
                "Write",
                new[] { typeof(byte[]), typeof(int), typeof(int) });
            write?.Invoke(serialPort, new object?[] { frame.Payload, 0, frame.Payload.Length });
            snapshot = snapshot with
            {
                LastMessage = $"Wrote {frame.Kind} frame ({frame.Payload.Length} bytes).",
                LastWriteAt = DateTimeOffset.UtcNow,
            };
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to write Buddy serial frame.");
            snapshot = snapshot with
            {
                Status = "failed",
                LastMessage = ex.GetBaseException().Message,
            };
        }
    }

    private void WriteFileFrameLocked(string rawPath, BuddyFrameSnapshot frame)
    {
        try
        {
            var path = ExpandPath(rawPath);
            var directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }
            File.AppendAllText(
                path,
                $"{frame.Timestamp:O} {frame.Kind} {Convert.ToHexString(frame.Payload)}{Environment.NewLine}");
            snapshot = snapshot with
            {
                Status = "file",
                Target = path,
                LastMessage = $"Appended {frame.Kind} frame ({frame.Payload.Length} bytes).",
                LastWriteAt = DateTimeOffset.UtcNow,
            };
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            logger.LogWarning(ex, "Failed to write Buddy file transport frame.");
            snapshot = snapshot with
            {
                Status = "failed",
                LastMessage = ex.Message,
            };
        }
    }

    private void CloseLocked()
    {
        if (serialPort is IDisposable disposable)
        {
            try
            {
                var isOpen = serialPortType?.GetProperty("IsOpen")?.GetValue(serialPort) as bool?;
                if (isOpen == true)
                {
                    serialPortType?.GetMethod("Close", BindingFlags.Instance | BindingFlags.Public)?.Invoke(serialPort, null);
                }
            }
            catch (Exception ex)
            {
                logger.LogDebug(ex, "Failed to close Buddy serial transport cleanly.");
            }
            finally
            {
                disposable.Dispose();
            }
        }

        serialPort = null;
        serialPortType = null;
        activeTarget = null;
    }

    private static string? NormalizeTarget(string selectedIdentifier)
    {
        var target = selectedIdentifier.Trim();
        if (string.IsNullOrWhiteSpace(target))
        {
            return null;
        }

        if (target.StartsWith("serial:", StringComparison.OrdinalIgnoreCase))
        {
            return target["serial:".Length..].Trim();
        }

        return target;
    }

    private static string ExpandPath(string path)
    {
        var trimmed = path.Trim();
        if (trimmed == "~")
        {
            return Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        }

        if (trimmed.StartsWith("~/", StringComparison.Ordinal) ||
            trimmed.StartsWith(@"~\", StringComparison.Ordinal))
        {
            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                trimmed[2..]);
        }

        return trimmed;
    }
}
