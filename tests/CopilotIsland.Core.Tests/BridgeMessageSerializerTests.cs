namespace CopilotIsland.Core.Tests;

public sealed class BridgeMessageSerializerTests
{
    [Fact]
    public void SerializeDeserialize_ApprovalRequest_RoundTripsBridgeContract()
    {
        BridgeMessage message = new ApprovalRequestBridgeMessage(
            new ApprovalRequestedEvent(
                new ApprovalRequestSnapshot(
                    "session-1",
                    "Bash",
                    "dotnet test",
                    "dotnet test CopilotIsland.slnx",
                    ["Allow", "Deny"],
                    1,
                    1)));

        var json = BridgeMessageSerializer.SerializeMessage(message);
        var deserialized = BridgeMessageSerializer.DeserializeMessage(json);

        Assert.Contains("\"kind\":\"approval-request\"", json);
        var approval = Assert.IsType<ApprovalRequestBridgeMessage>(deserialized);
        Assert.Equal("session-1", approval.Event.Approval.SessionId);
    }

    [Fact]
    public void SerializeDeserialize_ApprovalResponse_RoundTripsProviderPayload()
    {
        BridgeResponse response = new ApprovalBridgeResponse(
            PromptResponseFactory.CreateApproval("session-1", ApprovalDecision.Allow));

        var json = BridgeMessageSerializer.SerializeResponse(response);
        var deserialized = BridgeMessageSerializer.DeserializeResponse(json);

        Assert.Contains("\"kind\":\"approval-response\"", json);
        var approval = Assert.IsType<ApprovalBridgeResponse>(deserialized);
        Assert.Equal(ApprovalDecision.Allow, approval.Approval.Decision);
        Assert.Equal("""{"decision":"allow"}""", approval.Approval.ProviderResponseJson);
    }

    [Fact]
    public void SerializeDeserialize_QuestionResponseCommand_RoundTripsInteractivePayload()
    {
        BridgeMessage message = new QuestionResponseBridgeMessage(
            "session-1",
            ["A", "B"],
            "extra context",
            Skipped: false);

        var json = BridgeMessageSerializer.SerializeMessage(message);
        var deserialized = BridgeMessageSerializer.DeserializeMessage(json);

        Assert.Contains("\"kind\":\"question-response-command\"", json);
        var question = Assert.IsType<QuestionResponseBridgeMessage>(deserialized);
        Assert.Equal(["A", "B"], question.SelectedOptions);
        Assert.Equal("extra context", question.FreeText);
        Assert.False(question.Skipped);
    }

    [Fact]
    public void SerializeDeserialize_QuestionResponse_RoundTripsProviderPayload()
    {
        BridgeResponse response = new QuestionBridgeResponse(
            PromptResponseFactory.CreateQuestion("session-1", ["A"], "line one\nline two", skipped: false));

        var json = BridgeMessageSerializer.SerializeResponse(response);
        var deserialized = BridgeMessageSerializer.DeserializeResponse(json);

        Assert.Contains("\"kind\":\"question-response\"", json);
        var question = Assert.IsType<QuestionBridgeResponse>(deserialized);
        Assert.Equal(["A"], question.Question.SelectedOptions);
        Assert.Equal("line one\nline two", question.Question.FreeText);
        Assert.Equal("""{"skipped":false,"selectedOptions":["A"],"freeText":"line one\nline two"}""", question.Question.ProviderResponseJson);
    }
}
