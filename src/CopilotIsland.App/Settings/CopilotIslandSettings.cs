using CopilotIsland.Core;

namespace CopilotIsland.App.Settings;

public sealed record CopilotIslandSettings
{
    public GeneralSettings General { get; init; } = new();

    public BehaviorSettings Behavior { get; init; } = new();

    public DisplaySettings Display { get; init; } = new();

    public SoundSettings Sound { get; init; } = new();

    public TraySettings Tray { get; init; } = new();

    public HookSettings Hooks { get; init; } = new();

    public RemoteSettings Remote { get; init; } = new();

    public BuddySettings Buddy { get; init; } = new();

    public UpdateSettings Updates { get; init; } = new();

    public List<ShortcutBinding> Shortcuts { get; init; } = ShortcutDefaults.CreateDefaultBindings();
}

public sealed record GeneralSettings
{
    public string AppLanguage { get; init; } = "zh-CN";

    public string DisplayChoice { get; init; } = "auto";

    public string Theme { get; init; } = "light";

    public bool AllowHorizontalDrag { get; init; }

    public double PanelHorizontalOffset { get; init; }
}

public sealed record BehaviorSettings
{
    public bool HideInFullscreen { get; init; } = true;

    public bool HideWhenNoSession { get; init; } = true;

    public bool SmartSuppress { get; init; } = true;

    public bool CollapseOnMouseLeave { get; init; } = true;

    public bool AutoCollapseAfterSessionJump { get; init; }

    public bool AutoExpandOnCompletion { get; init; } = true;

    public string PluginSessionMode { get; init; } = "separate";

    public int SessionTimeoutMinutes { get; init; } = 30;

    public int RotationIntervalSeconds { get; init; } = 5;

    public int MaxToolHistory { get; init; } = 20;

    public string AutoApproveTools { get; init; } = "";

    public string ExcludedHookCwdSubstrings { get; init; } = "";

    public bool WebhookEnabled { get; init; }

    public string WebhookUrl { get; init; } = "";

    public string WebhookEventFilter { get; init; } = "";
}

public sealed record DisplaySettings
{
    public int MaxPanelHeight { get; init; } = 560;

    public int MaxVisibleSessions { get; init; } = 5;

    public int ContentFontSize { get; init; } = 11;

    public int AiMessageLines { get; init; } = 1;

    public bool ShowAgentDetails { get; init; }

    public string NotchHeightMode { get; init; } = "matchNotch";

    public double CustomNotchHeight { get; init; } = 37;

    public int MascotSpeed { get; init; } = 100;

    public string SessionGroupingMode { get; init; } = "all";

    public bool ShowToolStatus { get; init; } = true;

    public int CollapsedWidthScale { get; init; } = 100;

    public string DefaultSource { get; init; } = "claude";
}

public sealed record SoundSettings
{
    public bool Enabled { get; init; }

    public int Volume { get; init; } = 50;

    public bool SessionStart { get; init; } = true;

    public bool TaskComplete { get; init; } = true;

    public bool TaskError { get; init; } = true;

    public bool ApprovalNeeded { get; init; } = true;

    public bool PromptSubmit { get; init; }

    public bool Boot { get; init; } = true;

    public Dictionary<string, string> CustomPaths { get; init; } = new(StringComparer.Ordinal);
}

public sealed record TraySettings
{
    public bool Enabled { get; init; } = true;
}

public sealed record HookSettings
{
    public bool AutoRepairEnabled { get; init; } = true;

    public List<string> EnabledSources { get; init; } =
    [
        .. SourceRegistry.SupportedSources.Order(StringComparer.OrdinalIgnoreCase),
    ];

    public List<CustomCliDefinition> CustomClis { get; init; } = [];
}

public sealed record CustomCliDefinition
{
    public bool Enabled { get; init; } = true;

    public string Name { get; init; } = "";

    public string Source { get; init; } = "";

    public string ConfigPath { get; init; } = "";

    public string Format { get; init; } = "claude";

    public string ConfigKey { get; init; } = "hooks";
}

public sealed record RemoteSettings
{
    public bool AutoConnectEnabled { get; init; } = true;

    public List<RemoteHostSettings> Hosts { get; init; } = [];
}

public sealed record RemoteHostSettings
{
    public string Id { get; init; } = Guid.NewGuid().ToString("N");

    public string Name { get; init; } = "";

    public string Host { get; init; } = "";

    public string User { get; init; } = "";

    public int Port { get; init; } = 22;

    public string IdentityFile { get; init; } = "";

    public bool AutoConnect { get; init; } = true;

    public string SshAuthSock { get; init; } = "";
}

public sealed record BuddySettings
{
    public bool Enabled { get; init; }

    public int SyncIntervalSeconds { get; init; } = 5;

    public int ScreenBrightnessPercent { get; init; } = BuddyProtocol.DefaultBrightnessPercent;

    public string ScreenOrientation { get; init; } = "up";

    public string SelectedBuddyIdentifier { get; init; } = "";

    public string SelectedBuddyName { get; init; } = "";
}

public sealed record UpdateSettings
{
    public string Repository { get; init; } = "sinoser/CopilotIsland";

    public string FeedUrl { get; init; } = "";

    public bool IncludePrerelease { get; init; }

    public int CheckTimeoutSeconds { get; init; } = 10;
}

public enum ShortcutAction
{
    TogglePanel,
    Approve,
    ApproveAlways,
    Deny,
    SkipQuestion,
    JumpToTerminal,
}

[Flags]
public enum ShortcutModifiers : uint
{
    None = 0,
    Alt = 0x0001,
    Control = 0x0002,
    Shift = 0x0004,
    Windows = 0x0008,
}

public sealed record ShortcutBinding(
    ShortcutAction Action,
    bool Enabled,
    ShortcutModifiers Modifiers,
    int VirtualKey);

public static class ShortcutDefaults
{
    public const int KeyA = 0x41;
    public const int KeyD = 0x44;
    public const int KeyI = 0x49;
    public const int KeyJ = 0x4A;
    public const int KeyS = 0x53;

    public static List<ShortcutBinding> CreateDefaultBindings()
    {
        return
        [
            new(ShortcutAction.TogglePanel, true, ShortcutModifiers.Control | ShortcutModifiers.Shift, KeyI),
            new(ShortcutAction.Approve, false, ShortcutModifiers.Control | ShortcutModifiers.Shift, KeyA),
            new(ShortcutAction.ApproveAlways, false, ShortcutModifiers.Control | ShortcutModifiers.Shift | ShortcutModifiers.Alt, KeyA),
            new(ShortcutAction.Deny, false, ShortcutModifiers.Control | ShortcutModifiers.Shift, KeyD),
            new(ShortcutAction.SkipQuestion, false, ShortcutModifiers.Control | ShortcutModifiers.Shift, KeyS),
            new(ShortcutAction.JumpToTerminal, false, ShortcutModifiers.Control | ShortcutModifiers.Shift, KeyJ),
        ];
    }
}
