using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CopilotIsland.App.Services.Interfaces;
using CopilotIsland.App.Settings;
using CopilotIsland.Windows.ProviderHooks;

namespace CopilotIsland.App.ViewModels;

public sealed partial class SettingsWindowViewModel : ObservableObject, IDisposable
{
    private static readonly IReadOnlyList<string> BuiltInSoundNames =
    [
        "8bit_start",
        "8bit_complete",
        "8bit_error",
        "8bit_approval",
        "8bit_submit",
        "8bit_boot",
    ];

    private readonly ISettingsService settingsService;
    private readonly ILocalizationService localizationService;
    private readonly IThemeService themeService;
    private readonly SynchronizationContext? viewContext;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CustomCliCount))]
    [NotifyPropertyChangedFor(nameof(RemoteHostCount))]
    [NotifyPropertyChangedFor(nameof(ShortcutCount))]
    private CopilotIslandSettings settings;

    [ObservableProperty]
    private CustomCliEditorRowViewModel? selectedCustomCli;

    [ObservableProperty]
    private RemoteHostEditorRowViewModel? selectedRemoteHost;

    public SettingsWindowViewModel(ISettingsService settingsService, ILocalizationService localizationService, IThemeService themeService)
    {
        this.settingsService = settingsService;
        this.localizationService = localizationService;
        this.themeService = themeService;
        viewContext = SynchronizationContext.Current;
        settings = settingsService.Current;
        Text = new LocalizedTextViewModel(localizationService);

        General = GeneralSettingsEditorViewModel.FromSettings(settings.General, localizationService);
        Behavior = BehaviorSettingsEditorViewModel.FromSettings(settings.Behavior);
        Display = DisplaySettingsEditorViewModel.FromSettings(settings.Display);
        Sound = SoundSettingsEditorViewModel.FromSettings(settings.Sound, BuiltInSoundNames);
        Tray = TraySettingsEditorViewModel.FromSettings(settings.Tray);
        Remote = RemoteSettingsEditorViewModel.FromSettings(settings.Remote);
        Buddy = BuddySettingsEditorViewModel.FromSettings(settings.Buddy);
        Updates = UpdateSettingsEditorViewModel.FromSettings(settings.Updates);
        Shortcuts = [.. settings.Shortcuts.Select(ShortcutEditorRowViewModel.FromBinding)];
        Remote.Hosts.CollectionChanged += (_, _) => OnPropertyChanged(nameof(RemoteHostCount));

        var enabledSources = settings.Hooks.EnabledSources.ToHashSet(StringComparer.OrdinalIgnoreCase);
        ProviderSources =
        [
            .. WindowsProviderHookRegistry.BuiltInProviders.Select(provider =>
            {
                var row = new ProviderSourceEditorRowViewModel
                {
                    Enabled = enabledSources.Contains(provider.Source),
                    Name = provider.Name,
                    Source = provider.Source,
                };
                row.PropertyChanged += (_, args) =>
                {
                    if (args.PropertyName == nameof(ProviderSourceEditorRowViewModel.Enabled))
                    {
                        OnPropertyChanged(nameof(EnabledProviderSourceCount));
                    }
                };
                return row;
            }),
        ];
        CustomClis = [.. settings.Hooks.CustomClis.Select(CustomCliEditorRowViewModel.FromDefinition)];
        CustomClis.CollectionChanged += (_, _) => OnPropertyChanged(nameof(CustomCliCount));
        RefreshLanguageChoices();
        localizationService.LanguageChanged += OnLanguageChanged;
        themeService.ThemeChanged += OnThemeChanged;
    }

    public LocalizedTextViewModel Text { get; }

    public ObservableCollection<LanguageChoice> LanguageChoices { get; } = [];

    public GeneralSettingsEditorViewModel General { get; }

    public BehaviorSettingsEditorViewModel Behavior { get; }

    public DisplaySettingsEditorViewModel Display { get; }

    public SoundSettingsEditorViewModel Sound { get; }

    public TraySettingsEditorViewModel Tray { get; }

    public RemoteSettingsEditorViewModel Remote { get; }

    public BuddySettingsEditorViewModel Buddy { get; }

    public UpdateSettingsEditorViewModel Updates { get; }

    public ObservableCollection<ShortcutEditorRowViewModel> Shortcuts { get; }

    public ObservableCollection<ProviderSourceEditorRowViewModel> ProviderSources { get; }

    public ObservableCollection<CustomCliEditorRowViewModel> CustomClis { get; }

    public IReadOnlyList<string> CustomCliFormatOptions { get; } =
    [
        "claude",
        "nested",
        "flat",
        "copilot",
        "kimi-toml",
        "kiro-agent",
        "cline-files",
        "traecli-yaml",
        "opencode-plugin",
    ];

    public int ProviderSourceCount => ProviderSources.Count;

    public int EnabledProviderSourceCount => ProviderSources.Count(source => source.Enabled);

    public int CustomCliCount => CustomClis.Count;

    public int RemoteHostCount => Remote.Hosts.Count;

    public int ShortcutCount => Shortcuts.Count;

    public string SupportedCustomFormatsText =>
        localizationService.Format(AppText.SupportedCustomFormats, CustomCliFormatOptions.Count);

    public string ThemeToggleGlyph => themeService.Current == AppTheme.Dark ? "\uE706" : "\uE708";

    public string ThemeToggleLabel =>
        themeService.Current == AppTheme.Dark ? Text[nameof(AppText.ThemeLight)] : Text[nameof(AppText.ThemeDark)];

    public string ThemeToggleTooltip => ThemeToggleLabel;

    [RelayCommand]
    private void ToggleTheme() => themeService.Toggle();

    [RelayCommand]
    private void AddRemoteHost()
    {
        Remote.Hosts.Add(new RemoteHostEditorRowViewModel
        {
            Id = Guid.NewGuid().ToString("N"),
            Name = NextRemoteHostName(),
            Host = "",
            User = "",
            Port = 22,
            AutoConnect = true,
        });
        SelectedRemoteHost = Remote.Hosts[^1];
    }

    [RelayCommand]
    private void RemoveSelectedRemoteHost()
    {
        if (SelectedRemoteHost is null)
        {
            return;
        }

        var removedIndex = Remote.Hosts.IndexOf(SelectedRemoteHost);
        Remote.Hosts.Remove(SelectedRemoteHost);
        SelectedRemoteHost = Remote.Hosts.Count == 0
            ? null
            : Remote.Hosts[Math.Clamp(removedIndex, 0, Remote.Hosts.Count - 1)];
    }

    [RelayCommand]
    private void AddCustomCli()
    {
        var source = NextCustomSource();
        CustomClis.Add(new CustomCliEditorRowViewModel
        {
            Enabled = true,
            Name = localizationService.Text(AppText.CustomCliDefaultName),
            Source = source,
            ConfigPath = $".{source}\\settings.json",
            Format = "claude",
            ConfigKey = "hooks",
        });
        SelectedCustomCli = CustomClis[^1];
    }

    [RelayCommand]
    private void RemoveSelectedCustomCli()
    {
        if (SelectedCustomCli is null)
        {
            return;
        }

        var removedIndex = CustomClis.IndexOf(SelectedCustomCli);
        CustomClis.Remove(SelectedCustomCli);
        SelectedCustomCli = CustomClis.Count == 0
            ? null
            : CustomClis[Math.Clamp(removedIndex, 0, CustomClis.Count - 1)];
    }

    [RelayCommand]
    private void Save()
    {
        var customClis = CustomClis
            .Select(row => row.ToDefinition())
            .ToList();
        var enabledSources = ProviderSources
            .Where(row => row.Enabled)
            .Select(row => row.Source)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Order(StringComparer.OrdinalIgnoreCase)
            .ToList();
        var shortcuts = Shortcuts
            .Select(row => row.ToBinding())
            .ToList();

        Settings = settingsService.Update(current => current with
        {
            General = General.ToSettings(localizationService) with { Theme = current.General.Theme },
            Behavior = Behavior.ToSettings(),
            Display = Display.ToSettings(),
            Sound = Sound.ToSettings(),
            Tray = Tray.ToSettings(),
            Remote = Remote.ToSettings(),
            Buddy = Buddy.ToSettings(),
            Updates = Updates.ToSettings(),
            Shortcuts = shortcuts,
            Hooks = current.Hooks with
            {
                EnabledSources = enabledSources,
                CustomClis = customClis,
            },
        });
    }

    private string NextCustomSource()
    {
        var existing = CustomClis
            .Select(cli => cli.Source)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        for (var index = 1; ; index++)
        {
            var candidate = index == 1 ? "custom" : $"custom{index}";
            if (!existing.Contains(candidate))
            {
                return candidate;
            }
        }
    }

    private string NextRemoteHostName()
    {
        var baseName = localizationService.Text(AppText.RemoteHostDefaultName);
        var existing = Remote.Hosts
            .Select(host => host.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        for (var index = 1; ; index++)
        {
            var candidate = index == 1 ? baseName : $"{baseName} {index}";
            if (!existing.Contains(candidate))
            {
                return candidate;
            }
        }
    }

    private void OnLanguageChanged(object? sender, EventArgs e)
    {
        RunOnViewContext(() =>
        {
            Text.Refresh();
            RefreshLanguageChoices();
            OnPropertyChanged(nameof(SupportedCustomFormatsText));
            OnPropertyChanged(nameof(ThemeToggleLabel));
            OnPropertyChanged(nameof(ThemeToggleTooltip));
        });
    }

    private void OnThemeChanged(object? sender, AppTheme theme)
    {
        RunOnViewContext(() =>
        {
            OnPropertyChanged(nameof(ThemeToggleGlyph));
            OnPropertyChanged(nameof(ThemeToggleLabel));
            OnPropertyChanged(nameof(ThemeToggleTooltip));
        });
    }

    private void RefreshLanguageChoices()
    {
        LanguageChoices.Clear();
        foreach (var choice in localizationService.GetLanguageChoices())
        {
            LanguageChoices.Add(choice);
        }
    }

    private void RunOnViewContext(Action action)
    {
        if (viewContext is null || ReferenceEquals(SynchronizationContext.Current, viewContext))
        {
            action();
            return;
        }

        viewContext.Send(_ => action(), null);
    }

    public void Dispose()
    {
        localizationService.LanguageChanged -= OnLanguageChanged;
        themeService.ThemeChanged -= OnThemeChanged;
    }

    private static string TrimOrDefault(string value, string fallback)
    {
        return string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
    }

    private static int AtLeast(int value, int minimum)
    {
        return value < minimum ? minimum : value;
    }

    private static int Clamp(int value, int minimum, int maximum)
    {
        return Math.Clamp(value, minimum, maximum);
    }

    private static double AtLeast(double value, double minimum)
    {
        return value < minimum ? minimum : value;
    }

    public sealed partial class GeneralSettingsEditorViewModel : ObservableObject
    {
        [ObservableProperty]
        private string appLanguage = "zh-CN";

        [ObservableProperty]
        private string displayChoice = "auto";

        [ObservableProperty]
        private bool allowHorizontalDrag;

        [ObservableProperty]
        private double panelHorizontalOffset;

        public static GeneralSettingsEditorViewModel FromSettings(
            GeneralSettings settings,
            ILocalizationService localizationService)
        {
            return new GeneralSettingsEditorViewModel
            {
                AppLanguage = localizationService.NormalizeLanguageCode(settings.AppLanguage),
                DisplayChoice = settings.DisplayChoice,
                AllowHorizontalDrag = settings.AllowHorizontalDrag,
                PanelHorizontalOffset = settings.PanelHorizontalOffset,
            };
        }

        public GeneralSettings ToSettings(ILocalizationService localizationService)
        {
            return new GeneralSettings
            {
                AppLanguage = localizationService.NormalizeLanguageCode(AppLanguage),
                DisplayChoice = TrimOrDefault(DisplayChoice, "auto"),
                AllowHorizontalDrag = AllowHorizontalDrag,
                PanelHorizontalOffset = PanelHorizontalOffset,
            };
        }
    }

    public sealed partial class BehaviorSettingsEditorViewModel : ObservableObject
    {
        [ObservableProperty]
        private bool hideInFullscreen = true;

        [ObservableProperty]
        private bool hideWhenNoSession;

        [ObservableProperty]
        private bool smartSuppress = true;

        [ObservableProperty]
        private bool collapseOnMouseLeave = true;

        [ObservableProperty]
        private bool autoCollapseAfterSessionJump;

        [ObservableProperty]
        private bool autoExpandOnCompletion = true;

        [ObservableProperty]
        private string pluginSessionMode = "separate";

        [ObservableProperty]
        private int sessionTimeoutMinutes = 30;

        [ObservableProperty]
        private int rotationIntervalSeconds = 5;

        [ObservableProperty]
        private int maxToolHistory = 20;

        [ObservableProperty]
        private string autoApproveTools = string.Empty;

        [ObservableProperty]
        private string excludedHookCwdSubstrings = string.Empty;

        [ObservableProperty]
        private bool webhookEnabled;

        [ObservableProperty]
        private string webhookUrl = string.Empty;

        [ObservableProperty]
        private string webhookEventFilter = string.Empty;

        public static BehaviorSettingsEditorViewModel FromSettings(BehaviorSettings settings)
        {
            return new BehaviorSettingsEditorViewModel
            {
                HideInFullscreen = settings.HideInFullscreen,
                HideWhenNoSession = settings.HideWhenNoSession,
                SmartSuppress = settings.SmartSuppress,
                CollapseOnMouseLeave = settings.CollapseOnMouseLeave,
                AutoCollapseAfterSessionJump = settings.AutoCollapseAfterSessionJump,
                AutoExpandOnCompletion = settings.AutoExpandOnCompletion,
                PluginSessionMode = settings.PluginSessionMode,
                SessionTimeoutMinutes = settings.SessionTimeoutMinutes,
                RotationIntervalSeconds = settings.RotationIntervalSeconds,
                MaxToolHistory = settings.MaxToolHistory,
                AutoApproveTools = settings.AutoApproveTools,
                ExcludedHookCwdSubstrings = settings.ExcludedHookCwdSubstrings,
                WebhookEnabled = settings.WebhookEnabled,
                WebhookUrl = settings.WebhookUrl,
                WebhookEventFilter = settings.WebhookEventFilter,
            };
        }

        public BehaviorSettings ToSettings()
        {
            return new BehaviorSettings
            {
                HideInFullscreen = HideInFullscreen,
                HideWhenNoSession = HideWhenNoSession,
                SmartSuppress = SmartSuppress,
                CollapseOnMouseLeave = CollapseOnMouseLeave,
                AutoCollapseAfterSessionJump = AutoCollapseAfterSessionJump,
                AutoExpandOnCompletion = AutoExpandOnCompletion,
                PluginSessionMode = TrimOrDefault(PluginSessionMode, "separate"),
                SessionTimeoutMinutes = AtLeast(SessionTimeoutMinutes, 1),
                RotationIntervalSeconds = AtLeast(RotationIntervalSeconds, 1),
                MaxToolHistory = AtLeast(MaxToolHistory, 0),
                AutoApproveTools = AutoApproveTools.Trim(),
                ExcludedHookCwdSubstrings = ExcludedHookCwdSubstrings.Trim(),
                WebhookEnabled = WebhookEnabled,
                WebhookUrl = WebhookUrl.Trim(),
                WebhookEventFilter = WebhookEventFilter.Trim(),
            };
        }
    }

    public sealed partial class DisplaySettingsEditorViewModel : ObservableObject
    {
        [ObservableProperty]
        private int maxPanelHeight = 560;

        [ObservableProperty]
        private int maxVisibleSessions = 5;

        [ObservableProperty]
        private int contentFontSize = 11;

        [ObservableProperty]
        private int aiMessageLines = 1;

        [ObservableProperty]
        private bool showAgentDetails;

        [ObservableProperty]
        private string notchHeightMode = "matchNotch";

        [ObservableProperty]
        private double customNotchHeight = 37;

        [ObservableProperty]
        private int mascotSpeed = 100;

        [ObservableProperty]
        private string sessionGroupingMode = "all";

        [ObservableProperty]
        private bool showToolStatus = true;

        [ObservableProperty]
        private int collapsedWidthScale = 100;

        [ObservableProperty]
        private string defaultSource = "claude";

        public static DisplaySettingsEditorViewModel FromSettings(DisplaySettings settings)
        {
            return new DisplaySettingsEditorViewModel
            {
                MaxPanelHeight = settings.MaxPanelHeight,
                MaxVisibleSessions = settings.MaxVisibleSessions,
                ContentFontSize = settings.ContentFontSize,
                AiMessageLines = settings.AiMessageLines,
                ShowAgentDetails = settings.ShowAgentDetails,
                NotchHeightMode = settings.NotchHeightMode,
                CustomNotchHeight = settings.CustomNotchHeight,
                MascotSpeed = settings.MascotSpeed,
                SessionGroupingMode = settings.SessionGroupingMode,
                ShowToolStatus = settings.ShowToolStatus,
                CollapsedWidthScale = settings.CollapsedWidthScale,
                DefaultSource = settings.DefaultSource,
            };
        }

        public DisplaySettings ToSettings()
        {
            return new DisplaySettings
            {
                MaxPanelHeight = AtLeast(MaxPanelHeight, 120),
                MaxVisibleSessions = AtLeast(MaxVisibleSessions, 1),
                ContentFontSize = AtLeast(ContentFontSize, 8),
                AiMessageLines = AtLeast(AiMessageLines, 1),
                ShowAgentDetails = ShowAgentDetails,
                NotchHeightMode = TrimOrDefault(NotchHeightMode, "matchNotch"),
                CustomNotchHeight = AtLeast(CustomNotchHeight, 24),
                MascotSpeed = Clamp(MascotSpeed, 10, 300),
                SessionGroupingMode = TrimOrDefault(SessionGroupingMode, "all"),
                ShowToolStatus = ShowToolStatus,
                CollapsedWidthScale = Clamp(CollapsedWidthScale, 50, 200),
                DefaultSource = TrimOrDefault(DefaultSource, "claude"),
            };
        }
    }

    public sealed partial class SoundSettingsEditorViewModel : ObservableObject
    {
        [ObservableProperty]
        private bool enabled;

        [ObservableProperty]
        private int volume = 50;

        [ObservableProperty]
        private bool sessionStart = true;

        [ObservableProperty]
        private bool taskComplete = true;

        [ObservableProperty]
        private bool taskError = true;

        [ObservableProperty]
        private bool approvalNeeded = true;

        [ObservableProperty]
        private bool promptSubmit;

        [ObservableProperty]
        private bool boot = true;

        public ObservableCollection<SoundPathEditorRowViewModel> CustomPaths { get; } = [];

        public static SoundSettingsEditorViewModel FromSettings(
            SoundSettings settings,
            IEnumerable<string> soundNames)
        {
            var editor = new SoundSettingsEditorViewModel
            {
                Enabled = settings.Enabled,
                Volume = settings.Volume,
                SessionStart = settings.SessionStart,
                TaskComplete = settings.TaskComplete,
                TaskError = settings.TaskError,
                ApprovalNeeded = settings.ApprovalNeeded,
                PromptSubmit = settings.PromptSubmit,
                Boot = settings.Boot,
            };
            foreach (var soundName in soundNames.Concat(settings.CustomPaths.Keys).Distinct(StringComparer.Ordinal))
            {
                editor.CustomPaths.Add(new SoundPathEditorRowViewModel
                {
                    SoundName = soundName,
                    CustomPath = settings.CustomPaths.TryGetValue(soundName, out var path) ? path : string.Empty,
                });
            }

            return editor;
        }

        public SoundSettings ToSettings()
        {
            return new SoundSettings
            {
                Enabled = Enabled,
                Volume = Clamp(Volume, 0, 100),
                SessionStart = SessionStart,
                TaskComplete = TaskComplete,
                TaskError = TaskError,
                ApprovalNeeded = ApprovalNeeded,
                PromptSubmit = PromptSubmit,
                Boot = Boot,
                CustomPaths = CustomPaths
                    .Where(row => !string.IsNullOrWhiteSpace(row.SoundName) && !string.IsNullOrWhiteSpace(row.CustomPath))
                    .ToDictionary(row => row.SoundName.Trim(), row => row.CustomPath.Trim(), StringComparer.Ordinal),
            };
        }
    }

    public sealed partial class TraySettingsEditorViewModel : ObservableObject
    {
        [ObservableProperty]
        private bool enabled = true;

        public static TraySettingsEditorViewModel FromSettings(TraySettings settings)
        {
            return new TraySettingsEditorViewModel
            {
                Enabled = settings.Enabled,
            };
        }

        public TraySettings ToSettings()
        {
            return new TraySettings
            {
                Enabled = Enabled,
            };
        }
    }

    public sealed partial class RemoteSettingsEditorViewModel : ObservableObject
    {
        [ObservableProperty]
        private bool autoConnectEnabled = true;

        public ObservableCollection<RemoteHostEditorRowViewModel> Hosts { get; } = [];

        public static RemoteSettingsEditorViewModel FromSettings(RemoteSettings settings)
        {
            var editor = new RemoteSettingsEditorViewModel
            {
                AutoConnectEnabled = settings.AutoConnectEnabled,
            };
            foreach (var host in settings.Hosts)
            {
                editor.Hosts.Add(RemoteHostEditorRowViewModel.FromSettings(host));
            }

            return editor;
        }

        public RemoteSettings ToSettings()
        {
            return new RemoteSettings
            {
                AutoConnectEnabled = AutoConnectEnabled,
                Hosts = Hosts.Select(host => host.ToSettings()).ToList(),
            };
        }
    }

    public sealed partial class BuddySettingsEditorViewModel : ObservableObject
    {
        [ObservableProperty]
        private bool enabled;

        [ObservableProperty]
        private int syncIntervalSeconds = 5;

        [ObservableProperty]
        private int screenBrightnessPercent = 50;

        [ObservableProperty]
        private string screenOrientation = "up";

        [ObservableProperty]
        private string selectedBuddyIdentifier = string.Empty;

        [ObservableProperty]
        private string selectedBuddyName = string.Empty;

        public static BuddySettingsEditorViewModel FromSettings(BuddySettings settings)
        {
            return new BuddySettingsEditorViewModel
            {
                Enabled = settings.Enabled,
                SyncIntervalSeconds = settings.SyncIntervalSeconds,
                ScreenBrightnessPercent = settings.ScreenBrightnessPercent,
                ScreenOrientation = settings.ScreenOrientation,
                SelectedBuddyIdentifier = settings.SelectedBuddyIdentifier,
                SelectedBuddyName = settings.SelectedBuddyName,
            };
        }

        public BuddySettings ToSettings()
        {
            return new BuddySettings
            {
                Enabled = Enabled,
                SyncIntervalSeconds = AtLeast(SyncIntervalSeconds, 1),
                ScreenBrightnessPercent = Clamp(ScreenBrightnessPercent, 10, 100),
                ScreenOrientation = TrimOrDefault(ScreenOrientation, "up"),
                SelectedBuddyIdentifier = SelectedBuddyIdentifier.Trim(),
                SelectedBuddyName = SelectedBuddyName.Trim(),
            };
        }
    }

    public sealed partial class UpdateSettingsEditorViewModel : ObservableObject
    {
        [ObservableProperty]
        private string repository = "sinoser/CopilotIsland";

        [ObservableProperty]
        private string feedUrl = string.Empty;

        [ObservableProperty]
        private bool includePrerelease;

        [ObservableProperty]
        private int checkTimeoutSeconds = 10;

        public static UpdateSettingsEditorViewModel FromSettings(UpdateSettings settings)
        {
            return new UpdateSettingsEditorViewModel
            {
                Repository = settings.Repository,
                FeedUrl = settings.FeedUrl,
                IncludePrerelease = settings.IncludePrerelease,
                CheckTimeoutSeconds = settings.CheckTimeoutSeconds,
            };
        }

        public UpdateSettings ToSettings()
        {
            return new UpdateSettings
            {
                Repository = NormalizeRepository(Repository),
                FeedUrl = FeedUrl.Trim(),
                IncludePrerelease = IncludePrerelease,
                CheckTimeoutSeconds = Clamp(CheckTimeoutSeconds, 1, 60),
            };
        }

        private static string NormalizeRepository(string value)
        {
            var trimmed = value.Trim().Trim('/');
            return string.IsNullOrWhiteSpace(trimmed)
                ? "sinoser/CopilotIsland"
                : trimmed;
        }
    }
}

public sealed partial class ProviderSourceEditorRowViewModel : ObservableObject
{
    [ObservableProperty]
    private bool enabled = true;

    public string Name { get; init; } = string.Empty;

    public string Source { get; init; } = string.Empty;
}

public sealed partial class ShortcutEditorRowViewModel : ObservableObject
{
    [ObservableProperty]
    private bool enabled = true;

    [ObservableProperty]
    private string modifiersText = string.Empty;

    [ObservableProperty]
    private int virtualKey;

    public ShortcutAction Action { get; init; }

    public static ShortcutEditorRowViewModel FromBinding(ShortcutBinding binding)
    {
        return new ShortcutEditorRowViewModel
        {
            Action = binding.Action,
            Enabled = binding.Enabled,
            ModifiersText = binding.Modifiers.ToString(),
            VirtualKey = binding.VirtualKey,
        };
    }

    public ShortcutBinding ToBinding()
    {
        return new ShortcutBinding(
            Action,
            Enabled,
            Enum.TryParse<ShortcutModifiers>(ModifiersText, ignoreCase: true, out var modifiers)
                ? modifiers
                : ShortcutModifiers.None,
            Math.Clamp(VirtualKey, 0, 0xFFFF));
    }
}

public sealed partial class RemoteHostEditorRowViewModel : ObservableObject
{
    [ObservableProperty]
    private string id = Guid.NewGuid().ToString("N");

    [ObservableProperty]
    private string name = string.Empty;

    [ObservableProperty]
    private string host = string.Empty;

    [ObservableProperty]
    private string user = string.Empty;

    [ObservableProperty]
    private int port = 22;

    [ObservableProperty]
    private string identityFile = string.Empty;

    [ObservableProperty]
    private bool autoConnect = true;

    [ObservableProperty]
    private string sshAuthSock = string.Empty;

    public static RemoteHostEditorRowViewModel FromSettings(RemoteHostSettings settings)
    {
        return new RemoteHostEditorRowViewModel
        {
            Id = settings.Id,
            Name = settings.Name,
            Host = settings.Host,
            User = settings.User,
            Port = settings.Port,
            IdentityFile = settings.IdentityFile,
            AutoConnect = settings.AutoConnect,
            SshAuthSock = settings.SshAuthSock,
        };
    }

    public RemoteHostSettings ToSettings()
    {
        return new RemoteHostSettings
        {
            Id = string.IsNullOrWhiteSpace(Id) ? Guid.NewGuid().ToString("N") : Id.Trim(),
            Name = Name.Trim(),
            Host = Host.Trim(),
            User = User.Trim(),
            Port = Port <= 0 ? 22 : Port,
            IdentityFile = IdentityFile.Trim(),
            AutoConnect = AutoConnect,
            SshAuthSock = SshAuthSock.Trim(),
        };
    }
}

public sealed partial class SoundPathEditorRowViewModel : ObservableObject
{
    [ObservableProperty]
    private string customPath = string.Empty;

    public string SoundName { get; init; } = string.Empty;
}

public sealed partial class CustomCliEditorRowViewModel : ObservableObject
{
    [ObservableProperty]
    private bool enabled = true;

    [ObservableProperty]
    private string name = string.Empty;

    [ObservableProperty]
    private string source = string.Empty;

    [ObservableProperty]
    private string configPath = string.Empty;

    [ObservableProperty]
    private string format = "claude";

    [ObservableProperty]
    private string configKey = "hooks";

    public static CustomCliEditorRowViewModel FromDefinition(CustomCliDefinition definition)
    {
        return new CustomCliEditorRowViewModel
        {
            Enabled = definition.Enabled,
            Name = definition.Name,
            Source = definition.Source,
            ConfigPath = definition.ConfigPath,
            Format = definition.Format,
            ConfigKey = definition.ConfigKey,
        };
    }

    public CustomCliDefinition ToDefinition()
    {
        return new CustomCliDefinition
        {
            Enabled = Enabled,
            Name = Name.Trim(),
            Source = Source.Trim(),
            ConfigPath = ConfigPath.Trim(),
            Format = string.IsNullOrWhiteSpace(Format) ? "claude" : Format.Trim(),
            ConfigKey = string.IsNullOrWhiteSpace(ConfigKey) ? "hooks" : ConfigKey.Trim(),
        };
    }
}
