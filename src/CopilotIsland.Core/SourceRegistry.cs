namespace CopilotIsland.Core;

public static class SourceRegistry
{
    public static readonly IReadOnlySet<string> SupportedSources = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "claude",
        "codex",
        "gemini",
        "cursor",
        "cursor-cli",
        "trae",
        "traecn",
        "traecli",
        "copilot",
        "qoder",
        "qoder-cli",
        "droid",
        "codebuddy",
        "codybuddycn",
        "stepfun",
        "opencode",
        "antigravity",
        "workbuddy",
        "hermes",
        "qwen",
        "kimi",
        "pi",
        "kiro",
        "cline",
    };

    private static readonly IReadOnlyDictionary<string, string> Aliases = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["factory"] = "droid",
        ["ag"] = "antigravity",
        ["anti-gravity"] = "antigravity",
        ["anti gravity"] = "antigravity",
        ["work-buddy"] = "workbuddy",
        ["work body"] = "workbuddy",
        ["work-body"] = "workbuddy",
        ["workbody"] = "workbuddy",
        ["hermes-agent"] = "hermes",
        ["hermes-agents"] = "hermes",
        ["hermes agent"] = "hermes",
        ["hermes agents"] = "hermes",
        ["qwen-code"] = "qwen",
        ["qwencode"] = "qwen",
        ["cursor-agent"] = "cursor-cli",
        ["cursoragent"] = "cursor-cli",
        ["cursorcli"] = "cursor-cli",
        ["qodercli"] = "qoder-cli",
        ["kimi-cli"] = "kimi",
        ["kimicli"] = "kimi",
        ["kiro-cli"] = "kiro",
        ["kirocli"] = "kiro",
        ["codebuddycn"] = "codybuddycn",
        ["codybuddy-cn"] = "codybuddycn",
        ["step-fun"] = "stepfun",
        ["step fun"] = "stepfun",
        ["trae-cn"] = "traecn",
        ["trae_cn"] = "traecn",
        ["trae cn"] = "traecn",
    };

    public static string? Normalize(string? source)
    {
        var normalized = source?.Trim().ToLowerInvariant();
        if (string.IsNullOrEmpty(normalized))
        {
            return null;
        }

        var canonical = Aliases.TryGetValue(normalized, out var alias) ? alias : normalized;
        if (SupportedSources.Contains(canonical))
        {
            return canonical;
        }

        if (canonical.StartsWith("antigravity", StringComparison.Ordinal)) return "antigravity";
        if (canonical.StartsWith("workbuddy", StringComparison.Ordinal)) return "workbuddy";
        if (canonical.StartsWith("hermes", StringComparison.Ordinal)) return "hermes";
        if (canonical.StartsWith("qwen", StringComparison.Ordinal)) return "qwen";
        if (canonical.StartsWith("kiro", StringComparison.Ordinal)) return "kiro";
        if (canonical.StartsWith("kimi", StringComparison.Ordinal)) return "kimi";
        if (canonical.StartsWith("codybuddycn", StringComparison.Ordinal) || canonical.StartsWith("codebuddycn", StringComparison.Ordinal)) return "codybuddycn";
        if (canonical.StartsWith("stepfun", StringComparison.Ordinal)) return "stepfun";
        if (canonical.StartsWith("traecn", StringComparison.Ordinal)) return "traecn";
        if (canonical.StartsWith("traecli", StringComparison.Ordinal)) return "traecli";
        if (canonical.StartsWith("trae", StringComparison.Ordinal)) return "trae";

        return null;
    }
}
