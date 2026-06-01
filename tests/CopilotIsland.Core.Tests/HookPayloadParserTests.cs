using CopilotIsland.Core;

namespace CopilotIsland.Core.Tests;

public sealed class HookPayloadParserTests
{
    [Fact]
    public void Parse_PermissionRequest_ProducesApprovalRequest()
    {
        var islandEvent = HookPayloadParser.Parse(
            """
            {
              "hookEventName": "PermissionRequest",
              "session_id": "codex-123",
              "tool_name": "Bash",
              "tool_input": "dotnet test CopilotIsland.slnx",
              "cwd": "C:\\repo"
            }
            """,
            new HookPayloadParseContext("codex"));

        var approval = Assert.IsType<ApprovalRequestedEvent>(islandEvent);
        Assert.Equal("codex-123", approval.Approval.SessionId);
        Assert.Equal("Bash", approval.Approval.Tool);
        Assert.Contains("dotnet test", approval.Approval.Detail, StringComparison.Ordinal);
    }

    [Fact]
    public void Parse_UsesContextEventAndSession_WhenProviderPayloadOmitsThem()
    {
        var islandEvent = HookPayloadParser.Parse(
            """{"toolName":"Bash","command":"dotnet test CopilotIsland.slnx"}""",
            new HookPayloadParseContext(
                "codex",
                EventName: "PermissionRequest",
                SessionId: "provider-approval"));

        var approval = Assert.IsType<ApprovalRequestedEvent>(islandEvent);
        Assert.Equal("provider-approval", approval.Approval.SessionId);
        Assert.Equal("Bash", approval.Approval.Tool);
        Assert.Equal("dotnet test CopilotIsland.slnx", approval.Approval.Detail);
    }

    [Fact]
    public void Parse_AskUserQuestion_ProducesQuestionRequest()
    {
        var islandEvent = HookPayloadParser.Parse(
            """
            {
              "event": "AskUserQuestion",
              "sessionId": "qoder-question",
              "question": "Which path?",
              "options": [
                {"label": "IPC", "description": "Use pipe"},
                "Fixture"
              ],
              "allowsMultiple": true
            }
            """,
            new HookPayloadParseContext("qoder"));

        var question = Assert.IsType<QuestionRequestedEvent>(islandEvent);
        Assert.Equal("Which path?", question.Question.Question);
        Assert.True(question.Question.AllowsMultiple);
        Assert.Equal(["IPC", "Fixture"], question.Question.Options.Select(option => option.Label));
    }

    [Fact]
    public void Parse_Stop_ProducesCompletionEvent()
    {
        var islandEvent = HookPayloadParser.Parse(
            """{"type":"Stop","sessionId":"claude-main"}""",
            new HookPayloadParseContext("claude"));

        Assert.Equal("claude-main", Assert.IsType<SessionCompletedEvent>(islandEvent).SessionId);
    }

    [Fact]
    public void Parse_GenericHook_ProducesSessionUpdateWithAliases()
    {
        var islandEvent = HookPayloadParser.Parse(
            """
            {
              "eventName": "PostToolUse",
              "thread_id": "thread-1",
              "name": "Edit",
              "input": "src/App.cs",
              "workspacePath": "C:\\repo",
              "model_name": "gpt-5"
            }
            """,
            new HookPayloadParseContext("cursor-agent"));

        var updated = Assert.IsType<SessionUpdatedEvent>(islandEvent);
        Assert.Equal("thread-1", updated.SessionId);
        Assert.Equal("cursor-cli", updated.Session.Source);
        Assert.Equal(AgentStatus.Running, updated.Session.Status);
        Assert.Equal("Edit", updated.Session.CurrentTool);
        Assert.Equal("gpt-5", updated.Session.Model);
    }

    [Fact]
    public void Parse_RemotePayload_UsesPayloadSourceAndRemoteHostId()
    {
        var islandEvent = HookPayloadParser.Parse(
            """
            {
              "source": "cursor-agent",
              "eventName": "SessionStart",
              "sessionId": "thread-remote",
              "remoteHostId": "host-1",
              "prompt": "work remotely"
            }
            """,
            new HookPayloadParseContext("remote"));

        var updated = Assert.IsType<SessionUpdatedEvent>(islandEvent);
        Assert.Equal("cursor-cli", updated.Session.Source);
        Assert.True(updated.Session.IsRemote);
        Assert.Equal("host-1", updated.Session.ProviderSessionId);
    }
}
