using System.Text;
using System.Text.Json;

namespace CopilotIsland.Core;

public sealed record TranscriptSnapshot(
    string? Model,
    IReadOnlyList<ChatMessage> RecentMessages)
{
    public string? LastUserPrompt => RecentMessages.LastOrDefault(message => message.IsUser)?.Text;

    public string? LastAssistantMessage => RecentMessages.LastOrDefault(message => !message.IsUser)?.Text;

    public bool HasContent => !string.IsNullOrWhiteSpace(Model) || RecentMessages.Count > 0;
}

public static class TranscriptReader
{
    public const long DefaultTailBytes = 128 * 1024;
    private const int MaxRecentMessages = 6;

    public static TranscriptSnapshot ReadFileTail(string path, string source, long maxBytes = DefaultTailBytes)
    {
        if (!File.Exists(path))
        {
            return new TranscriptSnapshot(null, []);
        }

        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        var readBytes = Math.Min(stream.Length, Math.Max(0, maxBytes));
        stream.Seek(-readBytes, SeekOrigin.End);
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        return ParseTail(reader.ReadToEnd(), source);
    }

    public static TranscriptSnapshot ParseTail(string text, string source)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return new TranscriptSnapshot(null, []);
        }

        var normalizedSource = SourceRegistry.Normalize(source) ?? source;
        string? model = null;
        var messages = new List<(int Index, ChatMessage Message)>();
        var index = 0;

        foreach (var rawLine in text.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n'))
        {
            var line = rawLine.TrimStart('\uFEFF').Trim();
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            if (!TryParseObject(line, out var document))
            {
                continue;
            }

            using (document)
            {
                var root = document.RootElement;
                model ??= ExtractModel(root);
                foreach (var message in ExtractMessages(root, normalizedSource))
                {
                    messages.Add((index, message));
                }
            }

            index++;
        }

        var recent = messages
            .GroupBy(item => (item.Message.IsUser, item.Message.Text), item => item)
            .Select(group => group.Last())
            .OrderBy(item => item.Index)
            .TakeLast(MaxRecentMessages)
            .Select(item => item.Message)
            .ToArray();

        return new TranscriptSnapshot(model, recent);
    }

    private static bool TryParseObject(string line, out JsonDocument document)
    {
        try
        {
            document = JsonDocument.Parse(line);
            return document.RootElement.ValueKind == JsonValueKind.Object;
        }
        catch (JsonException)
        {
            document = null!;
            return false;
        }
    }

    private static string? ExtractModel(JsonElement root)
    {
        return FirstString(root, "model", "modelName", "model_name", "model_provider")
            ?? FirstString(Child(root, "payload"), "model", "modelName", "model_name", "model_provider")
            ?? FirstString(Child(root, "message"), "model", "modelName", "model_name", "model_provider")
            ?? FirstString(Child(root, "metadata"), "model", "modelName", "model_name", "model_provider");
    }

    private static IEnumerable<ChatMessage> ExtractMessages(JsonElement root, string source)
    {
        var type = FirstString(root, "type") ?? "";
        if (type.Equals("event_msg", StringComparison.OrdinalIgnoreCase)
            && Child(root, "payload") is { } payload)
        {
            var messageType = FirstString(payload, "type") ?? "";
            var text = FirstString(payload, "message", "text");
            if (!string.IsNullOrWhiteSpace(text))
            {
                if (messageType.Equals("user_message", StringComparison.OrdinalIgnoreCase))
                {
                    yield return new ChatMessage(true, text);
                    yield break;
                }

                if (messageType.Equals("agent_message", StringComparison.OrdinalIgnoreCase)
                    || messageType.Equals("assistant_message", StringComparison.OrdinalIgnoreCase))
                {
                    yield return new ChatMessage(false, text);
                    yield break;
                }
            }
        }

        if (type.Equals("response_item", StringComparison.OrdinalIgnoreCase)
            && Child(root, "payload") is { } responsePayload
            && TryExtractRoleMessage(responsePayload, source, out var responseItemMessage))
        {
            yield return responseItemMessage;
            yield break;
        }

        if (Child(root, "message") is { } message
            && TryExtractRoleMessage(message, source, out var nestedMessage))
        {
            yield return nestedMessage;
            yield break;
        }

        if (TryExtractRoleMessage(root, source, out var directMessage))
        {
            yield return directMessage;
        }
    }

    private static bool TryExtractRoleMessage(JsonElement element, string source, out ChatMessage message)
    {
        message = default!;
        var role = FirstString(element, "role", "author", "sender", "type");
        var isUser = IsUserRole(role);
        var isAssistant = IsAssistantRole(role, source);
        if (!isUser && !isAssistant)
        {
            return false;
        }

        var text = ExtractText(element);
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        message = new ChatMessage(isUser, text);
        return true;
    }

    private static bool IsUserRole(string? role)
    {
        return role is not null
            && (role.Equals("user", StringComparison.OrdinalIgnoreCase)
                || role.Equals("human", StringComparison.OrdinalIgnoreCase)
                || role.Equals("input", StringComparison.OrdinalIgnoreCase));
    }

    private static bool IsAssistantRole(string? role, string source)
    {
        if (role is null)
        {
            return false;
        }

        return role.Equals("assistant", StringComparison.OrdinalIgnoreCase)
            || role.Equals("agent", StringComparison.OrdinalIgnoreCase)
            || role.Equals("model", StringComparison.OrdinalIgnoreCase)
            || role.Equals("output", StringComparison.OrdinalIgnoreCase)
            || role.Equals("assistant_message", StringComparison.OrdinalIgnoreCase)
            || role.Equals(source, StringComparison.OrdinalIgnoreCase);
    }

    private static string? ExtractText(JsonElement element)
    {
        return FirstString(element, "text", "message", "content", "response", "output")
            ?? TextFrom(Child(element, "content"))
            ?? TextFrom(Child(element, "parts"))
            ?? TextFrom(Child(element, "delta"));
    }

    private static string? TextFrom(JsonElement? element)
    {
        if (element is null)
        {
            return null;
        }

        return element.Value.ValueKind switch
        {
            JsonValueKind.String => Clean(element.Value.GetString()),
            JsonValueKind.Array => JoinText(element.Value.EnumerateArray().Select(item => TextFrom(item))),
            JsonValueKind.Object => FirstString(element.Value, "text", "content", "message")
                ?? TextFrom(Child(element.Value, "content"))
                ?? TextFrom(Child(element.Value, "parts")),
            _ => null,
        };
    }

    private static string? JoinText(IEnumerable<string?> parts)
    {
        var text = string.Join(
            Environment.NewLine,
            parts.Where(part => !string.IsNullOrWhiteSpace(part)).Select(part => part!.Trim()));
        return string.IsNullOrWhiteSpace(text) ? null : text;
    }

    private static string? FirstString(JsonElement? element, params string[] names)
    {
        if (element is null || element.Value.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        foreach (var name in names)
        {
            if (!element.Value.TryGetProperty(name, out var value))
            {
                continue;
            }

            if (value.ValueKind == JsonValueKind.String)
            {
                var text = Clean(value.GetString());
                if (!string.IsNullOrWhiteSpace(text))
                {
                    return text;
                }
            }
        }

        return null;
    }

    private static JsonElement? Child(JsonElement element, string name)
    {
        return element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var child)
            ? child
            : null;
    }

    private static string? Clean(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var normalized = value.ReplaceLineEndings(Environment.NewLine).Trim();
        return normalized.Length > 1000 ? normalized[..1000] : normalized;
    }
}
