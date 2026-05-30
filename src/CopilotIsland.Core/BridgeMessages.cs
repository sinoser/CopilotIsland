using System.Text.Json.Serialization;

namespace CopilotIsland.Core;

[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(EventBridgeMessage), "event")]
[JsonDerivedType(typeof(ApprovalRequestBridgeMessage), "approval-request")]
[JsonDerivedType(typeof(QuestionRequestBridgeMessage), "question-request")]
[JsonDerivedType(typeof(ApprovalResponseBridgeMessage), "approval-response-command")]
[JsonDerivedType(typeof(QuestionResponseBridgeMessage), "question-response-command")]
public abstract record BridgeMessage;

public sealed record EventBridgeMessage(IslandEvent Event) : BridgeMessage;

public sealed record ApprovalRequestBridgeMessage(ApprovalRequestedEvent Event) : BridgeMessage;

public sealed record QuestionRequestBridgeMessage(QuestionRequestedEvent Event) : BridgeMessage;

public sealed record ApprovalResponseBridgeMessage(string SessionId, ApprovalDecision Decision) : BridgeMessage;

public sealed record QuestionResponseBridgeMessage(
    string SessionId,
    IReadOnlyList<string> SelectedOptions,
    string? FreeText,
    bool Skipped) : BridgeMessage;

[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(AcknowledgedBridgeResponse), "ack")]
[JsonDerivedType(typeof(ApprovalBridgeResponse), "approval-response")]
[JsonDerivedType(typeof(QuestionBridgeResponse), "question-response")]
[JsonDerivedType(typeof(ErrorBridgeResponse), "error")]
public abstract record BridgeResponse;

public sealed record AcknowledgedBridgeResponse() : BridgeResponse;

public sealed record ApprovalBridgeResponse(ApprovalResponseSnapshot Approval) : BridgeResponse;

public sealed record QuestionBridgeResponse(QuestionResponseSnapshot Question) : BridgeResponse;

public sealed record ErrorBridgeResponse(string Message) : BridgeResponse;
