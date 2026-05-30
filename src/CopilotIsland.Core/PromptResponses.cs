namespace CopilotIsland.Core;

public enum ApprovalDecision
{
    Allow,
    AlwaysAllow,
    Deny,
}

public sealed record ApprovalResponseSnapshot(
    string SessionId,
    ApprovalDecision Decision,
    string ProviderResponseJson);

public sealed record QuestionResponseSnapshot(
    string SessionId,
    IReadOnlyList<string> SelectedOptions,
    string? FreeText,
    bool Skipped,
    string ProviderResponseJson);

public static class PromptResponseFactory
{
    public static ApprovalResponseSnapshot CreateApproval(string sessionId, ApprovalDecision decision)
    {
        var providerResponseJson = decision switch
        {
            ApprovalDecision.Allow => """{"decision":"allow"}""",
            ApprovalDecision.AlwaysAllow => """{"decision":"alwaysAllow"}""",
            ApprovalDecision.Deny => """{"decision":"deny"}""",
            _ => """{"decision":"deny"}""",
        };

        return new ApprovalResponseSnapshot(sessionId, decision, providerResponseJson);
    }

    public static QuestionResponseSnapshot CreateQuestion(
        string sessionId,
        IReadOnlyList<string> selectedOptions,
        string? freeText,
        bool skipped)
    {
        var escapedText = JsonEscaper.Escape(freeText ?? string.Empty);
        var selectedJson = string.Join(
            ",",
            selectedOptions.Select(option => $"\"{JsonEscaper.Escape(option)}\""));
        var providerResponseJson = skipped
            ? """{"skipped":true}"""
            : $$"""{"skipped":false,"selectedOptions":[{{selectedJson}}],"freeText":"{{escapedText}}"}""";

        return new QuestionResponseSnapshot(sessionId, selectedOptions, freeText, skipped, providerResponseJson);
    }

    private static class JsonEscaper
    {
        public static string Escape(string value)
        {
            return value
                .Replace("\\", "\\\\", StringComparison.Ordinal)
                .Replace("\"", "\\\"", StringComparison.Ordinal)
                .Replace("\r", "\\r", StringComparison.Ordinal)
                .Replace("\n", "\\n", StringComparison.Ordinal);
        }
    }
}

