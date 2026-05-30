namespace CopilotIsland.Core;

public sealed record ApprovalRequestSnapshot(
    string SessionId,
    string Tool,
    string Summary,
    string Detail,
    IReadOnlyList<string> Actions,
    int QueuePosition,
    int QueueTotal);

public sealed record QuestionOptionSnapshot(string Label, string Description);

public sealed record QuestionRequestSnapshot(
    string SessionId,
    string Question,
    IReadOnlyList<QuestionOptionSnapshot> Options,
    bool AllowsMultiple,
    bool AllowsFreeText,
    int QueuePosition,
    int QueueTotal);
