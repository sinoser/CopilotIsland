using CopilotIsland.Core;

namespace CopilotIsland.Core.Tests;

public sealed class BuddyProtocolTests
{
    [Fact]
    public void EncodeMascotFrame_UsesSourceStatusAndTruncatedToolBytes()
    {
        var frame = BuddyProtocol.EncodeMascotFrame("qoder-cli", AgentStatus.Running, "abcdefghijklmnopqr");

        Assert.NotNull(frame);
        Assert.Equal(BuddyProtocol.MaxFrameBytes, frame.Length);
        Assert.Equal((byte)BuddyMascotId.Qoder, frame[0]);
        Assert.Equal((byte)BuddyStatusCode.Running, frame[1]);
        Assert.Equal(BuddyProtocol.MaxToolNameBytes, frame[2]);
        Assert.Equal("abcdefghijklmnopq"u8.ToArray(), frame[3..]);
    }

    [Fact]
    public void EncodeWorkspace_TrimsAndCapsAtTwentyBytes()
    {
        var frame = BuddyProtocol.EncodeWorkspace("  windows-wpf-conversion-long  ");

        Assert.Equal(BuddyProtocol.WorkspaceFrameMarker, frame[0]);
        Assert.Equal(BuddyProtocol.MaxWorkspaceNameBytes, frame[1]);
        Assert.Equal(BuddyProtocol.MaxWorkspaceFrameBytes, frame.Length);
    }

    [Fact]
    public void EncodeMessagePreview_SetsUserFlagAndTextLength()
    {
        var frame = BuddyProtocol.EncodeMessagePreview(2, 4, isUser: true, "hello");

        Assert.Equal(BuddyProtocol.MessagePreviewFrameMarker, frame[0]);
        Assert.Equal(2, frame[1]);
        Assert.Equal(4, frame[2]);
        Assert.Equal(0x80 | 5, frame[3]);
        Assert.Equal("hello"u8.ToArray(), frame[4..]);
    }

    [Fact]
    public void EncodeMessagePreview_DoesNotSplitUtf8Runes()
    {
        var frame = BuddyProtocol.EncodeMessagePreview(1, 1, isUser: false, "123456789012345🙂");

        Assert.Equal(15, frame[3]);
        Assert.Equal("123456789012345"u8.ToArray(), frame[4..]);
    }

    [Theory]
    [InlineData(-1, 10)]
    [InlineData(4, 10)]
    [InlineData(70.4, 70)]
    [InlineData(101, 100)]
    public void EncodeBrightness_ClampsPercent(double value, byte expected)
    {
        Assert.Equal([BuddyProtocol.BrightnessFrameMarker, expected], BuddyProtocol.EncodeBrightness(value));
    }

    [Fact]
    public void EncodeStats_UsesBigEndianToolCountAndClampsByteFields()
    {
        var frame = BuddyProtocol.EncodeStats(300, -1, 513, 999);

        Assert.Equal(
            [BuddyProtocol.StatsFrameMarker, 255, 0, 0x02, 0x01, 255],
            frame);
    }

    [Fact]
    public void EncodePairRequest_UsesSevenBytePaddedHostId()
    {
        var frame = BuddyProtocol.EncodePairRequest([1, 2, 3]);

        Assert.Equal([BuddyProtocol.PairRequestMarker, 1, 2, 3, 0, 0, 0], frame);
    }

    [Fact]
    public void EncodeUnpair_TruncatesHostIdToSixBytes()
    {
        var frame = BuddyProtocol.EncodeUnpair([1, 2, 3, 4, 5, 6, 7, 8]);

        Assert.Equal([BuddyProtocol.UnpairMarker, 1, 2, 3, 4, 5, 6], frame);
    }

    [Fact]
    public void DecodeUplink_RecognizesPairResponseBeforeMascotFocus()
    {
        var uplink = BuddyProtocol.DecodeUplink([BuddyProtocol.PairAcceptedMarker]);

        var pair = Assert.IsType<BuddyUplinkEvent.PairResponseEvent>(uplink);
        Assert.Equal(BuddyPairResponse.Accepted, pair.Response);
    }

    [Fact]
    public void DecodeUplink_RecognizesFocusAndControlCommands()
    {
        var focus = Assert.IsType<BuddyUplinkEvent.FocusEvent>(
            BuddyProtocol.DecodeUplink([(byte)BuddyMascotId.Codex]));
        var command = Assert.IsType<BuddyUplinkEvent.CommandEvent>(
            BuddyProtocol.DecodeUplink([(byte)BuddyControlCommand.SkipCurrentQuestion]));

        Assert.Equal(BuddyMascotId.Codex, focus.Mascot);
        Assert.Equal(BuddyControlCommand.SkipCurrentQuestion, command.Command);
    }

    [Fact]
    public void SourceMapping_FoldsAliasesIntoFirmwareSlots()
    {
        Assert.Equal(BuddyMascotId.Droid, BuddyMascotIdExtensions.FromSource("factory"));
        Assert.Equal(BuddyMascotId.Trae, BuddyMascotIdExtensions.FromSource("traecli"));
        Assert.Equal(BuddyMascotId.CodeBuddy, BuddyMascotIdExtensions.FromSource("codybuddycn"));
        Assert.Equal(BuddyMascotId.AntiGravity, BuddyMascotIdExtensions.FromSource("ag"));
    }
}
