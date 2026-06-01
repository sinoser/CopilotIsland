using System.Text.Json;
using System.Text.Json.Nodes;

namespace CopilotIsland.Core;

public sealed record HookPayloadParseContext(
    string Source,
    string? EventName = null,
    string? Cwd = null,
    string? SessionId = null);

public static class HookPayloadParser
{
    public static IslandEvent? Parse(string json, HookPayloadParseContext context)
    {
        JsonNode? root;
        try
        {
            root = JsonNode.Parse(json);
        }
        catch (JsonException)
        {
            return null;
        }

        if (root is not JsonObject obj)
        {
            return null;
        }

        var source = FirstString(obj, "source", "provider", "cli")
            ?? context.Source;
        var remoteHostId = FirstString(obj, "remoteHostId", "remote_host_id");
        var eventName = FirstString(obj, "hookEventName", "eventName", "event", "type", "hook_event_name")
            ?? context.EventName
            ?? "SessionUpdate";
        var sessionId = FirstString(obj, "sessionId", "session_id", "conversationId", "conversation_id", "threadId", "thread_id")
            ?? context.SessionId
            ?? FirstString(obj, "cwd", "workspace", "workspacePath")
            ?? $"{context.Source}-{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}";
        var cwd = FirstString(obj, "cwd", "workspace", "workspacePath", "projectPath")
            ?? context.Cwd;
        var tool = FirstString(obj, "toolName", "tool_name", "tool", "name")
            ?? FirstString(FirstObject(obj, "tool", "toolUse", "tool_use", "payload"), "name", "toolName", "tool_name")
            ?? "Agent";
        var toolInput = FirstString(obj, "toolInput", "tool_input", "input", "command", "description", "prompt")
            ?? FirstObject(obj, "tool", "toolUse", "tool_use", "payload")?.ToJsonString()
            ?? "";

        if (IsApprovalEvent(eventName))
        {
            return new ApprovalRequestedEvent(new ApprovalRequestSnapshot(
                sessionId,
                tool,
                Summarize(tool, toolInput),
                toolInput,
                ["Allow", "Always", "Deny"],
                QueuePosition: 1,
                QueueTotal: 1));
        }

        if (IsQuestionEvent(eventName, tool))
        {
            return new QuestionRequestedEvent(new QuestionRequestSnapshot(
                sessionId,
                FirstString(obj, "question", "prompt", "message") ?? toolInput,
                ParseQuestionOptions(obj),
                AllowsMultiple: FirstBool(obj, "allowsMultiple", "multiple", "multi_select") ?? false,
                AllowsFreeText: FirstBool(obj, "allowsFreeText", "freeText", "allow_free_text") ?? true,
                QueuePosition: 1,
                QueueTotal: 1));
        }

        if (IsCompletionEvent(eventName))
        {
            return new SessionCompletedEvent(sessionId);
        }

        return new SessionUpdatedEvent(
            sessionId,
            new SessionSnapshot
            {
                Source = SourceRegistry.Normalize(source) ?? source,
                Status = StatusFromEvent(eventName),
                CurrentTool = tool,
                ToolDescription = string.IsNullOrWhiteSpace(toolInput) ? null : Summarize(tool, toolInput),
                Cwd = cwd,
                Model = FirstString(obj, "model", "modelName", "model_name"),
                ProviderSessionId = remoteHostId ?? sessionId,
                LastUserPrompt = FirstString(obj, "prompt", "userPrompt", "user_prompt"),
                LastAssistantMessage = FirstString(obj, "assistantMessage", "assistant_message", "response"),
                IsRemote = !string.IsNullOrWhiteSpace(remoteHostId),
            });
    }

    private static bool IsApprovalEvent(string eventName)
    {
        return eventName.Equals("PermissionRequest", StringComparison.OrdinalIgnoreCase)
            || eventName.Equals("permission_request", StringComparison.OrdinalIgnoreCase)
            || eventName.Equals("PreToolUse", StringComparison.OrdinalIgnoreCase)
            || eventName.Equals("pre_tool_use", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsQuestionEvent(string eventName, string tool)
    {
        return eventName.Equals("QuestionRequest", StringComparison.OrdinalIgnoreCase)
            || eventName.Equals("AskUserQuestion", StringComparison.OrdinalIgnoreCase)
            || tool.Equals("AskUserQuestion", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsCompletionEvent(string eventName)
    {
        return eventName.Equals("Stop", StringComparison.OrdinalIgnoreCase)
            || eventName.Equals("SessionEnd", StringComparison.OrdinalIgnoreCase)
            || eventName.Equals("TaskComplete", StringComparison.OrdinalIgnoreCase)
            || eventName.Equals("TaskRoundComplete", StringComparison.OrdinalIgnoreCase)
            || eventName.Equals("session_end", StringComparison.OrdinalIgnoreCase);
    }

    private static AgentStatus StatusFromEvent(string eventName)
    {
        if (eventName.Contains("Tool", StringComparison.OrdinalIgnoreCase)
            || eventName.Contains("tool", StringComparison.Ordinal))
        {
            return AgentStatus.Running;
        }

        if (eventName.Contains("Prompt", StringComparison.OrdinalIgnoreCase)
            || eventName.Contains("SessionStart", StringComparison.OrdinalIgnoreCase))
        {
            return AgentStatus.Processing;
        }

        return AgentStatus.Running;
    }

    private static IReadOnlyList<QuestionOptionSnapshot> ParseQuestionOptions(JsonObject obj)
    {
        var array = FirstArray(obj, "options", "choices");
        if (array is null || array.Count == 0)
        {
            return [];
        }

        return array.Select(option =>
            {
                if (option is JsonValue value && value.TryGetValue<string>(out var label))
                {
                    return new QuestionOptionSnapshot(label, "");
                }

                if (option is JsonObject optionObj)
                {
                    var optionLabel = FirstString(optionObj, "label", "title", "value", "text") ?? "Option";
                    return new QuestionOptionSnapshot(
                        optionLabel,
                        FirstString(optionObj, "description", "detail") ?? "");
                }

                return new QuestionOptionSnapshot("Option", "");
            })
            .ToArray();
    }

    private static string Summarize(string tool, string detail)
    {
        if (string.IsNullOrWhiteSpace(detail))
        {
            return tool;
        }

        var normalized = detail.ReplaceLineEndings(" ").Trim();
        return normalized.Length <= 120 ? normalized : normalized[..120];
    }

    private static string? FirstString(JsonObject? obj, params string[] keys)
    {
        if (obj is null)
        {
            return null;
        }

        foreach (var key in keys)
        {
            if (obj.TryGetPropertyValue(key, out var value)
                && value is JsonValue jsonValue
                && jsonValue.TryGetValue<string>(out var text)
                && !string.IsNullOrWhiteSpace(text))
            {
                return text;
            }
        }

        return null;
    }

    private static bool? FirstBool(JsonObject obj, params string[] keys)
    {
        foreach (var key in keys)
        {
            if (obj.TryGetPropertyValue(key, out var value)
                && value is JsonValue jsonValue
                && jsonValue.TryGetValue<bool>(out var result))
            {
                return result;
            }
        }

        return null;
    }

    private static JsonObject? FirstObject(JsonObject obj, params string[] keys)
    {
        foreach (var key in keys)
        {
            if (obj.TryGetPropertyValue(key, out var value) && value is JsonObject child)
            {
                return child;
            }
        }

        return null;
    }

    private static JsonArray? FirstArray(JsonObject obj, params string[] keys)
    {
        foreach (var key in keys)
        {
            if (obj.TryGetPropertyValue(key, out var value) && value is JsonArray array)
            {
                return array;
            }
        }

        return null;
    }
}
