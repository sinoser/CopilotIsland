using CopilotIsland.Core;

namespace CopilotIsland.Core.Tests;

public sealed class TranscriptReaderTests
{
    [Fact]
    public void ParseTail_ReadsCodexEventMessagesAndModel()
    {
        var transcript = string.Join(
            "\n",
            """{"type":"session_meta","payload":{"model":"gpt-5"}}""",
            """{"type":"event_msg","payload":{"type":"user_message","message":"do the work"}}""",
            """{"type":"event_msg","payload":{"type":"agent_message","message":"working"}}""");

        var snapshot = TranscriptReader.ParseTail(transcript, "codex");

        Assert.Equal("gpt-5", snapshot.Model);
        Assert.Equal("do the work", snapshot.LastUserPrompt);
        Assert.Equal("working", snapshot.LastAssistantMessage);
        Assert.Equal(2, snapshot.RecentMessages.Count);
    }

    [Fact]
    public void ParseTail_ReadsClaudeStyleMessageObjects()
    {
        var transcript = string.Join(
            "\n",
            """{"message":{"role":"user","content":[{"type":"text","text":"hello"}]}}""",
            """{"message":{"role":"assistant","model":"sonnet","content":"hi"}}""");

        var snapshot = TranscriptReader.ParseTail(transcript, "claude");

        Assert.Equal("sonnet", snapshot.Model);
        Assert.Equal("hello", snapshot.LastUserPrompt);
        Assert.Equal("hi", snapshot.LastAssistantMessage);
    }
}
