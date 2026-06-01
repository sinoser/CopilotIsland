namespace CopilotIsland.Windows.ProviderHooks;

public static class WindowsProviderHookRegistry
{
    public static IReadOnlyList<WindowsProviderHookDefinition> BuiltInProviders { get; } =
    [
        new(
            "Claude Code",
            "claude",
            @".claude\settings.json",
            "hooks",
            WindowsHookFormat.Claude,
            [
                Event("UserPromptSubmit", 5, isAsync: true),
                Event("PreToolUse", 5, isAsync: false),
                Event("PostToolUse", 5, isAsync: true),
                Event("PostToolUseFailure", 5, isAsync: true),
                Event("PermissionRequest", 86400, isAsync: false),
                Event("Stop", 5, isAsync: true),
                Event("SubagentStart", 5, isAsync: true),
                Event("SubagentStop", 5, isAsync: true),
                Event("SessionStart", 5, isAsync: false),
                Event("SessionEnd", 5, isAsync: true),
                Event("Notification", 86400, isAsync: false),
                Event("PreCompact", 5, isAsync: true),
            ]),
        new(
            "Codex",
            "codex",
            "hooks.json",
            "hooks",
            WindowsHookFormat.Nested,
            [
                Event("SessionStart", 5, isAsync: false),
                Event("SessionEnd", 5, isAsync: true),
                Event("UserPromptSubmit", 5, isAsync: false),
                Event("PreToolUse", 5, isAsync: false),
                Event("PostToolUse", 5, isAsync: false),
                Event("PermissionRequest", 86400, isAsync: false),
                Event("Stop", 5, isAsync: false),
            ],
            UsesCodexHome: true),
        new("Gemini", "gemini", @".gemini\settings.json", "hooks", WindowsHookFormat.Nested, NestedDefaults()),
        new("Cursor", "cursor", @".cursor\hooks.json", "hooks", WindowsHookFormat.Flat, FlatDefaults()),
        new("Trae", "trae", @".trae\hooks.json", "hooks", WindowsHookFormat.Flat, FlatDefaults()),
        new("Trae CN", "traecn", @".trae-cn\hooks.json", "hooks", WindowsHookFormat.Flat, FlatDefaults()),
        new("TraeCli", "traecli", @".trae\traecli.yaml", "hooks", WindowsHookFormat.TraeCliYaml, TraeCliDefaults()),
        new("Qoder", "qoder", @".qoder\settings.json", "hooks", WindowsHookFormat.Claude, ClaudeDefaults()),
        new("Factory", "droid", @".factory\settings.json", "hooks", WindowsHookFormat.Claude, ClaudeDefaults()),
        new("CodeBuddy", "codebuddy", @".codebuddy\settings.json", "hooks", WindowsHookFormat.Claude, ClaudeDefaults()),
        new("CodyBuddyCN", "codybuddycn", @".codybuddycn\settings.json", "hooks", WindowsHookFormat.Claude, ClaudeDefaults()),
        new("StepFun", "stepfun", @".stepfun\settings.json", "hooks", WindowsHookFormat.Claude, ClaudeDefaults()),
        new("AntiGravity", "antigravity", @".antigravity\settings.json", "hooks", WindowsHookFormat.Claude, ClaudeDefaults()),
        new("WorkBuddy", "workbuddy", @".workbuddy\settings.json", "hooks", WindowsHookFormat.Claude, ClaudeDefaults()),
        new("Hermes", "hermes", @".hermes\settings.json", "hooks", WindowsHookFormat.Claude, ClaudeDefaults()),
        new(
            "Qwen Code",
            "qwen",
            @".qwen\settings.json",
            "hooks",
            WindowsHookFormat.Claude,
            [
                Event("UserPromptSubmit", 5000, isAsync: true),
                Event("PreToolUse", 5000, isAsync: false),
                Event("PostToolUse", 5000, isAsync: true),
                Event("PostToolUseFailure", 5000, isAsync: true),
                Event("PermissionRequest", 86400000, isAsync: false),
                Event("Stop", 5000, isAsync: true),
                Event("SubagentStart", 5000, isAsync: true),
                Event("SubagentStop", 5000, isAsync: true),
                Event("SessionStart", 5000, isAsync: false),
                Event("SessionEnd", 5000, isAsync: true),
                Event("Notification", 86400000, isAsync: false),
                Event("PreCompact", 5000, isAsync: true),
            ]),
        new(
            "Copilot",
            "copilot",
            @".copilot\hooks\codeisland.json",
            "hooks",
            WindowsHookFormat.Copilot,
            CopilotDefaults()),
        new("Kimi Code CLI", "kimi", @".kimi\config.toml", "hooks", WindowsHookFormat.KimiToml, KimiDefaults()),
        new("Kiro", "kiro", @".kiro\agents\codeisland.json", "hooks", WindowsHookFormat.KiroAgent, KiroDefaults()),
        new(
            "Cline",
            "cline",
            @"Documents\Cline\Hooks",
            string.Empty,
            WindowsHookFormat.ClineFiles,
            ClineDefaults()),
        new("OpenCode", "opencode", @".config\opencode\opencode.jsonc", "plugin", WindowsHookFormat.OpenCodePlugin, []),
        new("Pi", "pi", @".pi\settings.json", "hooks", WindowsHookFormat.Claude, ClaudeDefaults()),
    ];

    public static WindowsProviderHookDefinition? CreateCustomProvider(
        string name,
        string source,
        string configPath,
        string format,
        string configKey)
    {
        source = source.Trim();
        configPath = configPath.Trim();
        if (string.IsNullOrWhiteSpace(source) || string.IsNullOrWhiteSpace(configPath))
        {
            return null;
        }

        var hookFormat = ParseFormat(format);
        return new WindowsProviderHookDefinition(
            string.IsNullOrWhiteSpace(name) ? source : name.Trim(),
            source,
            configPath,
            string.IsNullOrWhiteSpace(configKey) ? "hooks" : configKey.Trim(),
            hookFormat,
            EventsForFormat(hookFormat));
    }

    private static WindowsProviderHookEvent Event(string name, int timeout, bool isAsync)
    {
        return new WindowsProviderHookEvent(name, timeout, isAsync);
    }

    private static IReadOnlyList<WindowsProviderHookEvent> ClaudeDefaults()
    {
        return
        [
            Event("UserPromptSubmit", 5, isAsync: true),
            Event("PreToolUse", 5, isAsync: false),
            Event("PostToolUse", 5, isAsync: true),
            Event("SessionStart", 5, isAsync: false),
            Event("SessionEnd", 5, isAsync: true),
            Event("Stop", 5, isAsync: true),
            Event("SubagentStart", 5, isAsync: true),
            Event("SubagentStop", 5, isAsync: true),
            Event("Notification", 86400, isAsync: false),
            Event("PreCompact", 5, isAsync: true),
        ];
    }

    private static IReadOnlyList<WindowsProviderHookEvent> NestedDefaults()
    {
        return
        [
            Event("SessionStart", 5, isAsync: false),
            Event("SessionEnd", 5, isAsync: true),
            Event("UserPromptSubmit", 5, isAsync: false),
            Event("PreToolUse", 5, isAsync: false),
            Event("PostToolUse", 5, isAsync: false),
            Event("Stop", 5, isAsync: false),
        ];
    }

    private static IReadOnlyList<WindowsProviderHookEvent> FlatDefaults()
    {
        return
        [
            Event("beforeSubmitPrompt", 5, isAsync: false),
            Event("beforeShellExecution", 5, isAsync: false),
            Event("afterShellExecution", 5, isAsync: false),
            Event("beforeReadFile", 5, isAsync: false),
            Event("afterFileEdit", 5, isAsync: false),
            Event("beforeMCPExecution", 5, isAsync: false),
            Event("afterMCPExecution", 5, isAsync: false),
            Event("afterAgentThought", 5, isAsync: false),
            Event("afterAgentResponse", 5, isAsync: false),
            Event("stop", 5, isAsync: false),
        ];
    }

    private static IReadOnlyList<WindowsProviderHookEvent> TraeCliDefaults()
    {
        return
        [
            Event("session_start", 5, isAsync: false),
            Event("session_end", 5, isAsync: true),
            Event("user_prompt_submit", 5, isAsync: true),
            Event("pre_tool_use", 5, isAsync: false),
            Event("post_tool_use", 5, isAsync: true),
            Event("post_tool_use_failure", 5, isAsync: true),
            Event("permission_request", 86400, isAsync: false),
            Event("notification", 86400, isAsync: false),
            Event("subagent_start", 5, isAsync: true),
            Event("subagent_stop", 5, isAsync: true),
            Event("stop", 5, isAsync: true),
            Event("pre_compact", 5, isAsync: true),
            Event("post_compact", 5, isAsync: true),
        ];
    }

    private static IReadOnlyList<WindowsProviderHookEvent> KimiDefaults()
    {
        return
        [
            Event("UserPromptSubmit", 5, isAsync: true),
            Event("PreToolUse", 5, isAsync: false),
            Event("PostToolUse", 5, isAsync: true),
            Event("PostToolUseFailure", 5, isAsync: true),
            Event("Stop", 5, isAsync: true),
            Event("SubagentStart", 5, isAsync: true),
            Event("SubagentStop", 5, isAsync: true),
            Event("SessionStart", 5, isAsync: false),
            Event("SessionEnd", 5, isAsync: true),
            Event("Notification", 600, isAsync: false),
            Event("PreCompact", 5, isAsync: true),
        ];
    }

    private static IReadOnlyList<WindowsProviderHookEvent> KiroDefaults()
    {
        return
        [
            Event("agentSpawn", 5, isAsync: false),
            Event("userPromptSubmit", 5, isAsync: true),
            Event("preToolUse", 5, isAsync: false),
            Event("postToolUse", 5, isAsync: true),
            Event("stop", 5, isAsync: true),
        ];
    }

    private static IReadOnlyList<WindowsProviderHookEvent> CopilotDefaults()
    {
        return
        [
            Event("sessionStart", 5, isAsync: false),
            Event("sessionEnd", 5, isAsync: true),
            Event("userPromptSubmitted", 5, isAsync: false),
            Event("preToolUse", 5, isAsync: false),
            Event("postToolUse", 5, isAsync: true),
            Event("errorOccurred", 5, isAsync: true),
        ];
    }

    private static IReadOnlyList<WindowsProviderHookEvent> ClineDefaults()
    {
        return
        [
            Event("UserPromptSubmit", 5, isAsync: true),
            Event("PreToolUse", 5, isAsync: false),
            Event("PostToolUse", 5, isAsync: true),
            Event("TaskStart", 5, isAsync: false),
            Event("TaskResume", 5, isAsync: true),
            Event("TaskCancel", 5, isAsync: true),
            Event("TaskComplete", 5, isAsync: true),
            Event("PreCompact", 5, isAsync: true),
        ];
    }

    private static WindowsHookFormat ParseFormat(string format)
    {
        return format.Trim().ToLowerInvariant() switch
        {
            "" or "claude" or "claude-json" => WindowsHookFormat.Claude,
            "nested" or "nested-json" => WindowsHookFormat.Nested,
            "flat" or "flat-json" => WindowsHookFormat.Flat,
            "copilot" => WindowsHookFormat.Copilot,
            "kimi" or "kimi-toml" or "toml" => WindowsHookFormat.KimiToml,
            "kiro" or "kiro-agent" => WindowsHookFormat.KiroAgent,
            "cline" or "cline-files" or "files" => WindowsHookFormat.ClineFiles,
            "traecli" or "traecli-yaml" or "yaml" => WindowsHookFormat.TraeCliYaml,
            "opencode" or "opencode-plugin" or "plugin" => WindowsHookFormat.OpenCodePlugin,
            _ => WindowsHookFormat.Unsupported,
        };
    }

    private static IReadOnlyList<WindowsProviderHookEvent> EventsForFormat(WindowsHookFormat format)
    {
        return format switch
        {
            WindowsHookFormat.Claude => ClaudeDefaults(),
            WindowsHookFormat.Nested => NestedDefaults(),
            WindowsHookFormat.Flat => FlatDefaults(),
            WindowsHookFormat.Copilot => CopilotDefaults(),
            WindowsHookFormat.KimiToml => KimiDefaults(),
            WindowsHookFormat.KiroAgent => KiroDefaults(),
            WindowsHookFormat.ClineFiles => ClineDefaults(),
            WindowsHookFormat.TraeCliYaml => TraeCliDefaults(),
            WindowsHookFormat.OpenCodePlugin => [],
            _ => [],
        };
    }
}
