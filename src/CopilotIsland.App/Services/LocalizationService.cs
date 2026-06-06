using System.Globalization;
using CopilotIsland.App.Services.Interfaces;

namespace CopilotIsland.App.Services;

public sealed class LocalizationService : ILocalizationService, IDisposable
{
    public const string ChineseLanguageCode = "zh-CN";
    public const string EnglishLanguageCode = "en-US";

    private static readonly IReadOnlyDictionary<AppText, string> ChineseTexts = new Dictionary<AppText, string>
    {
        [AppText.LanguageChinese] = "中文",
        [AppText.LanguageEnglish] = "English",
        [AppText.SettingsWindowTitle] = "CopilotIsland 设置",
        [AppText.SettingsSidebarTitle] = "设置",
        [AppText.Save] = "保存",
        [AppText.Summary] = "总览",
        [AppText.General] = "通用",
        [AppText.Behavior] = "行为",
        [AppText.Display] = "显示",
        [AppText.Sound] = "声音",
        [AppText.Keys] = "按键",
        [AppText.Remote] = "远程",
        [AppText.Buddy] = "Buddy",
        [AppText.Updates] = "更新",
        [AppText.Hooks] = "Hooks",
        [AppText.SettingsOverview] = "设置总览",
        [AppText.SettingsOverviewSubtitle] = "保存前快速检查当前编辑状态。",
        [AppText.Language] = "语言",
        [AppText.HookSources] = "Hook 来源",
        [AppText.CustomClis] = "自定义 CLI",
        [AppText.RemoteHosts] = "远程主机",
        [AppText.SmartSuppress] = "智能抑制",
        [AppText.TrayEnabled] = "托盘已启用",
        [AppText.BuddyBrightness] = "Buddy 亮度",
        [AppText.AutoCompletion] = "完成后展开",
        [AppText.Shortcuts] = "快捷键",
        [AppText.UpdateRepository] = "更新仓库",
        [AppText.PrereleaseUpdates] = "预发布更新",
        [AppText.GeneralSubtitle] = "语言、显示目标、面板拖拽和托盘可见性。",
        [AppText.AppLanguage] = "应用语言",
        [AppText.DisplayChoice] = "显示选择",
        [AppText.AllowDrag] = "允许拖拽",
        [AppText.HorizontalOffset] = "水平偏移",
        [AppText.BehaviorSubtitle] = "会话可见性、完成行为、Webhook 路由和清理策略。",
        [AppText.HideInFullscreen] = "全屏时隐藏",
        [AppText.HideWhenNoSession] = "无会话时隐藏",
        [AppText.CollapseOnMouseLeave] = "鼠标离开后折叠",
        [AppText.CollapseAfterJump] = "跳转后折叠",
        [AppText.AutoExpandCompletion] = "完成后自动展开",
        [AppText.PluginSessions] = "插件会话",
        [AppText.SessionTimeoutMinutes] = "会话超时分钟",
        [AppText.RotationIntervalSeconds] = "轮换间隔秒数",
        [AppText.MaxToolHistory] = "最大工具历史",
        [AppText.AutoApproveTools] = "自动批准工具",
        [AppText.ExcludedCwdText] = "排除 cwd 文本",
        [AppText.WebhookEnabled] = "启用 Webhook",
        [AppText.WebhookUrl] = "Webhook URL",
        [AppText.WebhookEventFilter] = "Webhook 事件过滤",
        [AppText.DisplaySubtitle] = "面板尺寸、内容密度、默认来源和 mascot 行为。",
        [AppText.MaxPanelHeight] = "最大面板高度",
        [AppText.MaxVisibleSessions] = "最大可见会话",
        [AppText.ContentFontSize] = "内容字号",
        [AppText.AiMessageLines] = "AI 消息行数",
        [AppText.ShowAgentDetails] = "显示 Agent 详情",
        [AppText.ShowToolStatus] = "显示工具状态",
        [AppText.NotchHeightMode] = "刘海高度模式",
        [AppText.CustomNotchHeight] = "自定义刘海高度",
        [AppText.MascotSpeed] = "Mascot 速度",
        [AppText.SessionGrouping] = "会话分组",
        [AppText.CollapsedWidthScale] = "折叠宽度比例",
        [AppText.DefaultSource] = "默认来源",
        [AppText.SoundSubtitle] = "通知音量、事件开关和可选自定义声音文件。",
        [AppText.Enabled] = "启用",
        [AppText.Volume] = "音量",
        [AppText.SessionStart] = "会话开始",
        [AppText.TaskComplete] = "任务完成",
        [AppText.TaskError] = "任务错误",
        [AppText.ApprovalNeeded] = "需要批准",
        [AppText.PromptSubmit] = "提交提示",
        [AppText.Boot] = "启动",
        [AppText.CustomSoundPaths] = "自定义声音路径",
        [AppText.Path] = "路径",
        [AppText.KeyboardShortcuts] = "键盘快捷键",
        [AppText.KeyboardShortcutsSubtitle] = "启用快捷键并编辑修饰键文本和虚拟键码。",
        [AppText.Action] = "操作",
        [AppText.On] = "开",
        [AppText.Modifiers] = "修饰键",
        [AppText.Vk] = "VK",
        [AppText.RemoteSubtitle] = "用于远程监控流程的可选 SSH 主机配置。",
        [AppText.AutoConnect] = "自动连接",
        [AppText.Auto] = "自动",
        [AppText.Name] = "名称",
        [AppText.Host] = "主机",
        [AppText.User] = "用户",
        [AppText.Port] = "端口",
        [AppText.Identity] = "身份文件",
        [AppText.Add] = "添加",
        [AppText.Remove] = "删除",
        [AppText.BuddySubtitle] = "可选伴随设备配置。没有配对设备时保持禁用。",
        [AppText.SyncIntervalSeconds] = "同步间隔秒数",
        [AppText.BrightnessPercent] = "亮度百分比",
        [AppText.Orientation] = "方向",
        [AppText.SelectedId] = "选中 ID",
        [AppText.SelectedName] = "选中名称",
        [AppText.UpdatesSubtitle] = "更新检查使用的发布源配置。",
        [AppText.GitHubRepository] = "GitHub 仓库",
        [AppText.FeedUrl] = "Feed URL",
        [AppText.IncludePrerelease] = "包含预发布",
        [AppText.TimeoutSeconds] = "超时秒数",
        [AppText.HooksSubtitle] = "选择内置 provider 并定义自定义 CLI。保存后从托盘重新安装 hooks。",
        [AppText.BuiltInProviders] = "内置 providers",
        [AppText.Source] = "来源",
        [AppText.ConfigPath] = "配置路径",
        [AppText.Format] = "格式",
        [AppText.Key] = "键",
        [AppText.SupportedCustomFormats] = "支持的自定义格式：{0}",
        [AppText.TraySettings] = "设置...",
        [AppText.TrayTogglePanel] = "显示/隐藏面板",
        [AppText.TrayReinstallHooks] = "重新安装 Hooks",
        [AppText.TrayExportDiagnostics] = "导出诊断",
        [AppText.TrayCheckUpdates] = "检查更新",
        [AppText.TrayQuit] = "退出",
        [AppText.OverlayIdle] = "空闲",
        [AppText.OverlayApproval] = "批准",
        [AppText.OverlayQuestion] = "问题",
        [AppText.OverlayComplete] = "完成",
        [AppText.OverlayThinking] = "思考中",
        [AppText.OverlayZeroSessions] = "0 个会话",
        [AppText.OverlayPermissionRequest] = "权限请求",
        [AppText.OverlayWaitingForAnswer] = "等待回答",
        [AppText.OverlayTaskComplete] = "任务完成",
        [AppText.OverlayFixture] = "示例数据",
        [AppText.OverlaySkip] = "跳过",
        [AppText.OverlayConfirm] = "确认",
        [AppText.OverlayTaskCompleteTitle] = "任务完成",
        [AppText.OverlaySoundTooltip] = "声音",
        [AppText.OverlaySettingsTooltip] = "设置",
        [AppText.OverlayQuitTooltip] = "退出",
        [AppText.ApprovalAllow] = "允许",
        [AppText.ApprovalAlways] = "始终允许",
        [AppText.ApprovalDeny] = "拒绝",
        [AppText.CustomCliDefaultName] = "自定义 CLI",
        [AppText.RemoteHostDefaultName] = "远程主机",
        [AppText.ThemeLight] = "浅色",
        [AppText.ThemeDark] = "深色",
    };

    private static readonly IReadOnlyDictionary<AppText, string> EnglishTexts = new Dictionary<AppText, string>
    {
        [AppText.LanguageChinese] = "Chinese",
        [AppText.LanguageEnglish] = "English",
        [AppText.SettingsWindowTitle] = "CopilotIsland Settings",
        [AppText.SettingsSidebarTitle] = "Settings",
        [AppText.Save] = "Save",
        [AppText.Summary] = "Summary",
        [AppText.General] = "General",
        [AppText.Behavior] = "Behavior",
        [AppText.Display] = "Display",
        [AppText.Sound] = "Sound",
        [AppText.Keys] = "Keys",
        [AppText.Remote] = "Remote",
        [AppText.Buddy] = "Buddy",
        [AppText.Updates] = "Updates",
        [AppText.Hooks] = "Hooks",
        [AppText.SettingsOverview] = "Settings Overview",
        [AppText.SettingsOverviewSubtitle] = "A quick read of the current editing state before you save it.",
        [AppText.Language] = "Language",
        [AppText.HookSources] = "Hook sources",
        [AppText.CustomClis] = "Custom CLIs",
        [AppText.RemoteHosts] = "Remote hosts",
        [AppText.SmartSuppress] = "Smart suppress",
        [AppText.TrayEnabled] = "Tray enabled",
        [AppText.BuddyBrightness] = "Buddy brightness",
        [AppText.AutoCompletion] = "Auto completion",
        [AppText.Shortcuts] = "Shortcuts",
        [AppText.UpdateRepository] = "Update repository",
        [AppText.PrereleaseUpdates] = "Prerelease updates",
        [AppText.GeneralSubtitle] = "Language, display targeting, panel drag behavior, and tray visibility.",
        [AppText.AppLanguage] = "App language",
        [AppText.DisplayChoice] = "Display choice",
        [AppText.AllowDrag] = "Allow drag",
        [AppText.HorizontalOffset] = "Horizontal offset",
        [AppText.BehaviorSubtitle] = "Session visibility, completion behavior, webhook routing, and cleanup policy.",
        [AppText.HideInFullscreen] = "Hide in fullscreen",
        [AppText.HideWhenNoSession] = "Hide when no session",
        [AppText.CollapseOnMouseLeave] = "Collapse on mouse leave",
        [AppText.CollapseAfterJump] = "Collapse after jump",
        [AppText.AutoExpandCompletion] = "Auto expand completion",
        [AppText.PluginSessions] = "Plugin sessions",
        [AppText.SessionTimeoutMinutes] = "Session timeout minutes",
        [AppText.RotationIntervalSeconds] = "Rotation interval seconds",
        [AppText.MaxToolHistory] = "Max tool history",
        [AppText.AutoApproveTools] = "Auto approve tools",
        [AppText.ExcludedCwdText] = "Excluded cwd text",
        [AppText.WebhookEnabled] = "Webhook enabled",
        [AppText.WebhookUrl] = "Webhook url",
        [AppText.WebhookEventFilter] = "Webhook event filter",
        [AppText.DisplaySubtitle] = "Panel dimensions, content density, source defaults, and mascot behavior.",
        [AppText.MaxPanelHeight] = "Max panel height",
        [AppText.MaxVisibleSessions] = "Max visible sessions",
        [AppText.ContentFontSize] = "Content font size",
        [AppText.AiMessageLines] = "AI message lines",
        [AppText.ShowAgentDetails] = "Show agent details",
        [AppText.ShowToolStatus] = "Show tool status",
        [AppText.NotchHeightMode] = "Notch height mode",
        [AppText.CustomNotchHeight] = "Custom notch height",
        [AppText.MascotSpeed] = "Mascot speed",
        [AppText.SessionGrouping] = "Session grouping",
        [AppText.CollapsedWidthScale] = "Collapsed width scale",
        [AppText.DefaultSource] = "Default source",
        [AppText.SoundSubtitle] = "Notification volume, event toggles, and optional custom sound files.",
        [AppText.Enabled] = "Enabled",
        [AppText.Volume] = "Volume",
        [AppText.SessionStart] = "Session start",
        [AppText.TaskComplete] = "Task complete",
        [AppText.TaskError] = "Task error",
        [AppText.ApprovalNeeded] = "Approval needed",
        [AppText.PromptSubmit] = "Prompt submit",
        [AppText.Boot] = "Boot",
        [AppText.CustomSoundPaths] = "Custom sound paths",
        [AppText.Path] = "Path",
        [AppText.KeyboardShortcuts] = "Keyboard Shortcuts",
        [AppText.KeyboardShortcutsSubtitle] = "Enable shortcuts and edit their modifier text and virtual key codes.",
        [AppText.Action] = "Action",
        [AppText.On] = "On",
        [AppText.Modifiers] = "Modifiers",
        [AppText.Vk] = "VK",
        [AppText.RemoteSubtitle] = "Optional SSH host configuration for remote monitoring flows.",
        [AppText.AutoConnect] = "Auto connect",
        [AppText.Auto] = "Auto",
        [AppText.Name] = "Name",
        [AppText.Host] = "Host",
        [AppText.User] = "User",
        [AppText.Port] = "Port",
        [AppText.Identity] = "Identity",
        [AppText.Add] = "Add",
        [AppText.Remove] = "Remove",
        [AppText.BuddySubtitle] = "Optional companion device configuration. Leave disabled when no device is paired.",
        [AppText.SyncIntervalSeconds] = "Sync interval seconds",
        [AppText.BrightnessPercent] = "Brightness percent",
        [AppText.Orientation] = "Orientation",
        [AppText.SelectedId] = "Selected id",
        [AppText.SelectedName] = "Selected name",
        [AppText.UpdatesSubtitle] = "Release feed configuration used by update checks.",
        [AppText.GitHubRepository] = "GitHub repository",
        [AppText.FeedUrl] = "Feed URL",
        [AppText.IncludePrerelease] = "Include prerelease",
        [AppText.TimeoutSeconds] = "Timeout seconds",
        [AppText.HooksSubtitle] = "Choose built-in providers and define custom CLIs. Reinstall hooks from the tray after saving.",
        [AppText.BuiltInProviders] = "Built-in providers",
        [AppText.Source] = "Source",
        [AppText.ConfigPath] = "Config path",
        [AppText.Format] = "Format",
        [AppText.Key] = "Key",
        [AppText.SupportedCustomFormats] = "Supported custom formats: {0}",
        [AppText.TraySettings] = "Settings...",
        [AppText.TrayTogglePanel] = "Show/Hide Panel",
        [AppText.TrayReinstallHooks] = "Reinstall Hooks",
        [AppText.TrayExportDiagnostics] = "Export Diagnostics",
        [AppText.TrayCheckUpdates] = "Check Updates",
        [AppText.TrayQuit] = "Quit",
        [AppText.OverlayIdle] = "idle",
        [AppText.OverlayApproval] = "approval",
        [AppText.OverlayQuestion] = "question",
        [AppText.OverlayComplete] = "complete",
        [AppText.OverlayThinking] = "thinking",
        [AppText.OverlayZeroSessions] = "0 sessions",
        [AppText.OverlayPermissionRequest] = "permission request",
        [AppText.OverlayWaitingForAnswer] = "waiting for answer",
        [AppText.OverlayTaskComplete] = "task complete",
        [AppText.OverlayFixture] = "fixture",
        [AppText.OverlaySkip] = "Skip",
        [AppText.OverlayConfirm] = "Confirm",
        [AppText.OverlayTaskCompleteTitle] = "Task complete",
        [AppText.OverlaySoundTooltip] = "Sound",
        [AppText.OverlaySettingsTooltip] = "Settings",
        [AppText.OverlayQuitTooltip] = "Quit",
        [AppText.ApprovalAllow] = "Allow",
        [AppText.ApprovalAlways] = "Always",
        [AppText.ApprovalDeny] = "Deny",
        [AppText.CustomCliDefaultName] = "Custom CLI",
        [AppText.RemoteHostDefaultName] = "Remote host",
        [AppText.ThemeLight] = "Light",
        [AppText.ThemeDark] = "Dark",
    };

    private readonly ISettingsService settingsService;
    private AppLanguage currentLanguage;

    public LocalizationService(ISettingsService settingsService)
    {
        this.settingsService = settingsService;
        currentLanguage = ResolveLanguage(settingsService.Current.General.AppLanguage);
        settingsService.SettingsChanged += OnSettingsChanged;
    }

    public event EventHandler? LanguageChanged;

    public AppLanguage CurrentLanguage => currentLanguage;

    public string CurrentLanguageCode => ToLanguageCode(currentLanguage);

    public string NormalizeLanguageCode(string? language)
    {
        return ToLanguageCode(ResolveLanguage(language));
    }

    public string Text(AppText text)
    {
        var texts = currentLanguage == AppLanguage.English ? EnglishTexts : ChineseTexts;
        return texts.TryGetValue(text, out var value)
            ? value
            : EnglishTexts.TryGetValue(text, out var fallback)
                ? fallback
                : text.ToString();
    }

    public string Format(AppText text, params object[] args)
    {
        return string.Format(CultureInfo.CurrentCulture, Text(text), args);
    }

    public IReadOnlyList<LanguageChoice> GetLanguageChoices()
    {
        return
        [
            new(ChineseLanguageCode, Text(AppText.LanguageChinese)),
            new(EnglishLanguageCode, Text(AppText.LanguageEnglish)),
        ];
    }

    public void Dispose()
    {
        settingsService.SettingsChanged -= OnSettingsChanged;
    }

    private void OnSettingsChanged(object? sender, Settings.CopilotIslandSettings settings)
    {
        var nextLanguage = ResolveLanguage(settings.General.AppLanguage);
        if (nextLanguage == currentLanguage)
        {
            return;
        }

        currentLanguage = nextLanguage;
        LanguageChanged?.Invoke(this, EventArgs.Empty);
    }

    private static string ToLanguageCode(AppLanguage language)
    {
        return language == AppLanguage.English ? EnglishLanguageCode : ChineseLanguageCode;
    }

    private static AppLanguage ResolveLanguage(string? language)
    {
        var normalized = (language ?? string.Empty).Trim();
        if (normalized.Length == 0)
        {
            return AppLanguage.Chinese;
        }

        return normalized.ToLowerInvariant() switch
        {
            "en" or "en-us" or "english" => AppLanguage.English,
            "zh" or "zh-cn" or "zh-hans" or "chinese" or "system" => AppLanguage.Chinese,
            _ => AppLanguage.Chinese,
        };
    }
}
