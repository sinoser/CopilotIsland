using System.Text;

namespace CopilotIsland.Core;

public static class BuddyProtocol
{
    public const string ServiceUuid = "0000beef-0000-1000-8000-00805f9b34fb";
    public const string WriteCharacteristicUuid = "0000beef-0001-1000-8000-00805f9b34fb";
    public const string NotifyCharacteristicUuid = "0000beef-0002-1000-8000-00805f9b34fb";
    public const string AdvertisedDeviceName = "Buddy";

    public const int MaxToolNameBytes = 17;
    public const int MaxFrameBytes = 3 + MaxToolNameBytes;
    public const int MaxWorkspaceNameBytes = 18;
    public const int MaxWorkspaceFrameBytes = 2 + MaxWorkspaceNameBytes;
    public const int MaxMessagePreviewBytes = 16;
    public const int MaxMessagePreviewFrameBytes = 4 + MaxMessagePreviewBytes;
    public const int MaxModelNameBytes = 18;
    public const int MaxToolHistoryNameBytes = 11;
    public const int HostIdLength = 6;

    public const byte BrightnessFrameMarker = 0xFE;
    public const byte OrientationFrameMarker = 0xFD;
    public const byte WorkspaceFrameMarker = 0xFC;
    public const byte MessagePreviewFrameMarker = 0xFB;
    public const byte StatsFrameMarker = 0xFA;
    public const byte ModelFrameMarker = 0xF9;
    public const byte SubagentFrameMarker = 0xF8;
    public const byte EventFrameMarker = 0xF7;
    public const byte TimeHintFrameMarker = 0xF6;
    public const byte ToolHistoryFrameMarker = 0xF5;

    public const byte PairRequestMarker = 0xE0;
    public const byte UnpairMarker = 0xE1;
    public const byte PairAcceptedMarker = 0xE0;
    public const byte PairRejectedMarker = 0xE1;
    public const byte PairPendingMarker = 0xE2;

    public const byte MinBrightnessPercent = 10;
    public const byte MaxBrightnessPercent = 100;
    public const byte DefaultBrightnessPercent = 70;
    public const int FirmwareInactivityTimeoutMs = 60_000;

    public static byte ClampBrightnessPercent(double percent)
    {
        if (double.IsNaN(percent) || double.IsInfinity(percent))
        {
            return DefaultBrightnessPercent;
        }

        return (byte)Math.Clamp((int)Math.Round(percent), MinBrightnessPercent, MaxBrightnessPercent);
    }

    public static byte[] EncodeMascotFrame(BuddyMascotId mascot, BuddyStatusCode status, string? toolName = null)
    {
        var toolBytes = TruncateUtf8(toolName, MaxToolNameBytes);
        return [(byte)mascot, (byte)status, (byte)toolBytes.Length, .. toolBytes];
    }

    public static byte[]? EncodeMascotFrame(string? source, AgentStatus status, string? toolName = null)
    {
        var mascot = BuddyMascotIdExtensions.FromSource(source);
        return mascot is null
            ? null
            : EncodeMascotFrame(mascot.Value, BuddyStatusCodeExtensions.FromAgentStatus(status), toolName);
    }

    public static byte[] EncodeWorkspace(string? workspaceName)
    {
        var bytes = TruncateUtf8(NormalizeOptionalText(workspaceName), MaxWorkspaceNameBytes);
        return [WorkspaceFrameMarker, (byte)bytes.Length, .. bytes];
    }

    public static byte[] EncodeMessagePreview(int index, int total, bool isUser, string? text)
    {
        var bytes = TruncateUtf8(NormalizeOptionalText(text), MaxMessagePreviewBytes);
        var flagsAndLen = (byte)((isUser ? 0x80 : 0x00) | bytes.Length);
        return [(byte)MessagePreviewFrameMarker, ClampByte(index), ClampByte(total), flagsAndLen, .. bytes];
    }

    public static byte[] EncodeBrightness(double percent)
    {
        return [BrightnessFrameMarker, ClampBrightnessPercent(percent)];
    }

    public static byte[] EncodeOrientation(BuddyScreenOrientation orientation)
    {
        return [OrientationFrameMarker, (byte)orientation];
    }

    public static byte[] EncodeModel(string? modelName)
    {
        var bytes = TruncateUtf8(modelName, MaxModelNameBytes);
        return [ModelFrameMarker, (byte)bytes.Length, .. bytes];
    }

    public static byte[] EncodeStats(
        int activeSessionCount,
        int totalSessionCount,
        int toolCallCount,
        int sessionDurationMinutes)
    {
        var toolCalls = Math.Clamp(toolCallCount, 0, ushort.MaxValue);
        return
        [
            StatsFrameMarker,
            ClampByte(activeSessionCount),
            ClampByte(totalSessionCount),
            (byte)(toolCalls >> 8),
            (byte)(toolCalls & 0xFF),
            ClampByte(sessionDurationMinutes),
        ];
    }

    public static byte[] EncodeSubagentCount(int count)
    {
        return [SubagentFrameMarker, (byte)Math.Clamp(count, 0, 15)];
    }

    public static byte[] EncodeEvent(BuddyEventId eventId)
    {
        return [EventFrameMarker, (byte)eventId];
    }

    public static byte[] EncodeTimeHint(int hour)
    {
        return [TimeHintFrameMarker, (byte)Math.Clamp(hour, 0, 23)];
    }

    public static byte[] EncodeToolHistory(int index, bool success, string toolName)
    {
        var bytes = TruncateUtf8(toolName, MaxToolHistoryNameBytes);
        var flagsAndLen = (byte)((success ? 0x80 : 0x00) | bytes.Length);
        return [ToolHistoryFrameMarker, ClampByte(index), flagsAndLen, .. bytes];
    }

    public static byte[] EncodeToolHistoryClear()
    {
        return [ToolHistoryFrameMarker, 0, 0];
    }

    public static byte[] EncodePairRequest(ReadOnlySpan<byte> hostId)
    {
        return EncodeHostIdFrame(PairRequestMarker, hostId);
    }

    public static byte[] EncodeUnpair(ReadOnlySpan<byte> hostId)
    {
        return EncodeHostIdFrame(UnpairMarker, hostId);
    }

    public static BuddyUplinkEvent? DecodeUplink(ReadOnlySpan<byte> payload)
    {
        if (payload.IsEmpty)
        {
            return null;
        }

        var first = payload[0];
        if (Enum.IsDefined(typeof(BuddyPairResponse), first))
        {
            return BuddyUplinkEvent.FromPairResponse((BuddyPairResponse)first);
        }

        if (Enum.IsDefined(typeof(BuddyMascotId), first))
        {
            return BuddyUplinkEvent.FromFocus((BuddyMascotId)first);
        }

        if (Enum.IsDefined(typeof(BuddyControlCommand), first))
        {
            return BuddyUplinkEvent.FromCommand((BuddyControlCommand)first);
        }

        return null;
    }

    private static byte[] EncodeHostIdFrame(byte marker, ReadOnlySpan<byte> hostId)
    {
        var frame = new byte[1 + HostIdLength];
        frame[0] = marker;
        hostId[..Math.Min(hostId.Length, HostIdLength)].CopyTo(frame.AsSpan(1));
        return frame;
    }

    private static byte[] TruncateUtf8(string? value, int limit)
    {
        if (string.IsNullOrEmpty(value))
        {
            return [];
        }

        var bytes = new List<byte>(Math.Min(value.Length, limit));
        Span<byte> buffer = stackalloc byte[4];
        foreach (var rune in value.EnumerateRunes())
        {
            var written = rune.EncodeToUtf8(buffer);
            if (bytes.Count + written > limit)
            {
                break;
            }

            for (var index = 0; index < written; index++)
            {
                bytes.Add(buffer[index]);
            }
        }

        return [.. bytes];
    }

    private static string? NormalizeOptionalText(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value;
    }

    private static byte ClampByte(int value)
    {
        return (byte)Math.Clamp(value, 0, byte.MaxValue);
    }
}

public enum BuddyControlCommand : byte
{
    ApproveCurrentPermission = 0xF0,
    DenyCurrentPermission = 0xF1,
    SkipCurrentQuestion = 0xF2,
}

public enum BuddyPairResponse : byte
{
    Accepted = 0xE0,
    Rejected = 0xE1,
    Pending = 0xE2,
}

public enum BuddyScreenOrientation : byte
{
    Up = 0,
    Down = 1,
}

public enum BuddyMascotId : byte
{
    Claude = 0,
    Codex = 1,
    Gemini = 2,
    Cursor = 3,
    Copilot = 4,
    Trae = 5,
    Qoder = 6,
    Droid = 7,
    CodeBuddy = 8,
    StepFun = 9,
    OpenCode = 10,
    Qwen = 11,
    AntiGravity = 12,
    WorkBuddy = 13,
    Hermes = 14,
    Kimi = 15,
}

public enum BuddyStatusCode : byte
{
    Idle = 0,
    Processing = 1,
    Running = 2,
    WaitingApproval = 3,
    WaitingQuestion = 4,
}

public enum BuddyEventId : byte
{
    Start = 0,
    Complete = 1,
    Error = 2,
    Approval = 3,
    Submit = 4,
}

public abstract record BuddyUplinkEvent
{
    public sealed record FocusEvent(BuddyMascotId Mascot) : BuddyUplinkEvent;

    public sealed record CommandEvent(BuddyControlCommand Command) : BuddyUplinkEvent;

    public sealed record PairResponseEvent(BuddyPairResponse Response) : BuddyUplinkEvent;

    public static BuddyUplinkEvent FromFocus(BuddyMascotId mascot)
    {
        return new FocusEvent(mascot);
    }

    public static BuddyUplinkEvent FromCommand(BuddyControlCommand command)
    {
        return new CommandEvent(command);
    }

    public static BuddyUplinkEvent FromPairResponse(BuddyPairResponse response)
    {
        return new PairResponseEvent(response);
    }
}

public static class BuddyMascotIdExtensions
{
    public static BuddyMascotId? FromSource(string? source)
    {
        return SourceRegistry.Normalize(source) switch
        {
            "claude" => BuddyMascotId.Claude,
            "codex" => BuddyMascotId.Codex,
            "gemini" => BuddyMascotId.Gemini,
            "cursor" or "cursor-cli" => BuddyMascotId.Cursor,
            "copilot" => BuddyMascotId.Copilot,
            "trae" or "traecn" or "traecli" => BuddyMascotId.Trae,
            "qoder" or "qoder-cli" => BuddyMascotId.Qoder,
            "droid" => BuddyMascotId.Droid,
            "codebuddy" or "codybuddycn" => BuddyMascotId.CodeBuddy,
            "stepfun" => BuddyMascotId.StepFun,
            "opencode" => BuddyMascotId.OpenCode,
            "qwen" => BuddyMascotId.Qwen,
            "antigravity" => BuddyMascotId.AntiGravity,
            "workbuddy" => BuddyMascotId.WorkBuddy,
            "hermes" => BuddyMascotId.Hermes,
            "kimi" => BuddyMascotId.Kimi,
            _ => null,
        };
    }
}

public static class BuddyStatusCodeExtensions
{
    public static BuddyStatusCode FromAgentStatus(AgentStatus status)
    {
        return status switch
        {
            AgentStatus.Idle => BuddyStatusCode.Idle,
            AgentStatus.Processing => BuddyStatusCode.Processing,
            AgentStatus.Running => BuddyStatusCode.Running,
            AgentStatus.WaitingApproval => BuddyStatusCode.WaitingApproval,
            AgentStatus.WaitingQuestion => BuddyStatusCode.WaitingQuestion,
            _ => BuddyStatusCode.Idle,
        };
    }
}
