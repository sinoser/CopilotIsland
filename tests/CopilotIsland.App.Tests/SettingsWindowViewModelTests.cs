using CopilotIsland.App.Services;
using CopilotIsland.App.Services.Interfaces;
using CopilotIsland.App.Settings;
using CopilotIsland.App.ViewModels;
using CopilotIsland.Windows.ProviderHooks;

namespace CopilotIsland.App.Tests;

public sealed class SettingsWindowViewModelTests
{
    [Fact]
    public void Constructor_ProjectsCustomCliRowsAndFormatOptions()
    {
        var settings = new CopilotIslandSettings
        {
            Hooks = new HookSettings
            {
                CustomClis =
                [
                    new CustomCliDefinition
                    {
                        Enabled = false,
                        Name = "My CLI",
                        Source = "mycli",
                        ConfigPath = @".mycli\settings.json",
                        Format = "nested",
                        ConfigKey = "hooks",
                    },
                ],
            },
        };

        var viewModel = CreateViewModel(new FixedSettingsService(settings));

        var row = Assert.Single(viewModel.CustomClis);
        Assert.False(row.Enabled);
        Assert.Equal("My CLI", row.Name);
        Assert.Equal("mycli", row.Source);
        Assert.Contains("traecli-yaml", viewModel.CustomCliFormatOptions);
        Assert.Contains("opencode-plugin", viewModel.CustomCliFormatOptions);
    }

    [Fact]
    public void Constructor_ProjectsBuiltInProviderSourcesAndHonorsEnabledSources()
    {
        var settings = new CopilotIslandSettings
        {
            Hooks = new HookSettings
            {
                EnabledSources = ["claude", "codex"],
            },
        };

        var viewModel = CreateViewModel(new FixedSettingsService(settings));

        Assert.Equal(WindowsProviderHookRegistry.BuiltInProviders.Count, viewModel.ProviderSourceCount);
        Assert.Equal(2, viewModel.EnabledProviderSourceCount);
        Assert.Contains(
            viewModel.ProviderSources,
            source => source is { Enabled: true, Name: "Claude Code", Source: "claude" });
        Assert.Contains(
            viewModel.ProviderSources,
            source => source is { Enabled: true, Name: "Codex", Source: "codex" });
        Assert.Contains(
            viewModel.ProviderSources,
            source => source is { Enabled: false, Source: "gemini" });
    }

    [Fact]
    public void ProviderEnabledChange_NotifiesEnabledProviderSourceCount()
    {
        var viewModel = CreateViewModel(new FixedSettingsService(new CopilotIslandSettings
        {
            Hooks = new HookSettings
            {
                EnabledSources = ["claude"],
            },
        }));
        var changedProperties = new List<string>();
        viewModel.PropertyChanged += (_, args) => changedProperties.Add(args.PropertyName!);

        viewModel.ProviderSources.Single(source => source.Source == "claude").Enabled = false;

        Assert.Equal(0, viewModel.EnabledProviderSourceCount);
        Assert.Contains(nameof(SettingsWindowViewModel.EnabledProviderSourceCount), changedProperties);
    }

    [Fact]
    public void Save_PersistsEnabledBuiltInSourcesWithoutCustomCliSources()
    {
        var service = new FixedSettingsService(new CopilotIslandSettings
        {
            Hooks = new HookSettings
            {
                EnabledSources = ["claude", "codex"],
                CustomClis =
                [
                    new CustomCliDefinition
                    {
                        Name = "My CLI",
                        Source = "mycli",
                        ConfigPath = @".mycli\settings.json",
                        Format = "nested",
                        ConfigKey = "hooks",
                    },
                ],
            },
        });
        var viewModel = CreateViewModel(service);
        viewModel.ProviderSources.Single(source => source.Source == "codex").Enabled = false;
        viewModel.ProviderSources.Single(source => source.Source == "gemini").Enabled = true;

        viewModel.SaveCommand.Execute(null);

        Assert.Equal(["claude", "gemini"], service.Current.Hooks.EnabledSources);
        Assert.DoesNotContain("mycli", service.Current.Hooks.EnabledSources);
        var customCli = Assert.Single(service.Current.Hooks.CustomClis);
        Assert.Equal("mycli", customCli.Source);
    }

    [Fact]
    public void Save_PersistsEditableSettingsSections()
    {
        var service = new FixedSettingsService(new CopilotIslandSettings
        {
            General = new GeneralSettings
            {
                AppLanguage = "en",
                DisplayChoice = "auto",
            },
            Behavior = new BehaviorSettings
            {
                PluginSessionMode = "merge",
                SessionTimeoutMinutes = 30,
                RotationIntervalSeconds = 5,
                MaxToolHistory = 20,
            },
            Display = new DisplaySettings
            {
                MascotSpeed = 100,
                CollapsedWidthScale = 100,
            },
            Sound = new SoundSettings
            {
                Enabled = true,
                Volume = 50,
                CustomPaths = new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["8bit_start"] = @"C:\old.wav",
                },
            },
            Tray = new TraySettings { Enabled = false },
            Remote = new RemoteSettings
            {
                AutoConnectEnabled = false,
                Hosts =
                [
                    new RemoteHostSettings
                    {
                        Id = "remote-one",
                        Name = " Prod ",
                        Host = " host.local ",
                        User = " zhouh ",
                        Port = 2222,
                        IdentityFile = @" C:\keys\id_ed25519 ",
                        AutoConnect = false,
                        SshAuthSock = " agent.sock ",
                    },
                ],
            },
            Buddy = new BuddySettings
            {
                Enabled = true,
                SyncIntervalSeconds = 5,
                ScreenBrightnessPercent = 50,
                ScreenOrientation = "up",
                SelectedBuddyIdentifier = " buddy-id ",
                SelectedBuddyName = " Buddy ",
            },
            Updates = new UpdateSettings
            {
                Repository = " sinoser/CopilotIsland ",
                FeedUrl = " https://api.github.com/repos/sinoser/CopilotIsland/releases ",
                IncludePrerelease = false,
                CheckTimeoutSeconds = 10,
            },
            Shortcuts =
            [
                new ShortcutBinding(ShortcutAction.TogglePanel, true, ShortcutModifiers.Control, ShortcutDefaults.KeyI),
            ],
        });
        var viewModel = CreateViewModel(service);

        viewModel.General.AppLanguage = " zh-CN ";
        viewModel.General.DisplayChoice = " primary ";
        viewModel.General.AllowHorizontalDrag = true;
        viewModel.General.PanelHorizontalOffset = 12.5;
        viewModel.Behavior.SessionTimeoutMinutes = 0;
        viewModel.Behavior.RotationIntervalSeconds = 0;
        viewModel.Behavior.AutoApproveTools = " Bash,Edit ";
        viewModel.Behavior.WebhookUrl = " https://example.invalid/hook ";
        viewModel.Display.MaxVisibleSessions = 0;
        viewModel.Display.MascotSpeed = 500;
        viewModel.Display.CollapsedWidthScale = 25;
        viewModel.Display.DefaultSource = " codex ";
        viewModel.Sound.Volume = 150;
        viewModel.Sound.CustomPaths.Single(path => path.SoundName == "8bit_start").CustomPath = @" C:\sounds\start.wav ";
        viewModel.Tray.Enabled = true;
        viewModel.Remote.AutoConnectEnabled = true;
        viewModel.Remote.Hosts[0].Port = 0;
        viewModel.Buddy.SyncIntervalSeconds = 0;
        viewModel.Buddy.ScreenBrightnessPercent = 5;
        viewModel.Buddy.ScreenOrientation = " left ";
        viewModel.Updates.Repository = " sinoser/CopilotIsland/ ";
        viewModel.Updates.FeedUrl = " https://example.invalid/releases ";
        viewModel.Updates.IncludePrerelease = true;
        viewModel.Updates.CheckTimeoutSeconds = 0;
        viewModel.Shortcuts[0].Enabled = false;
        viewModel.Shortcuts[0].ModifiersText = "Control, Shift";
        viewModel.Shortcuts[0].VirtualKey = 0x41;

        viewModel.SaveCommand.Execute(null);

        Assert.Equal("zh-CN", service.Current.General.AppLanguage);
        Assert.Equal("primary", service.Current.General.DisplayChoice);
        Assert.True(service.Current.General.AllowHorizontalDrag);
        Assert.Equal(12.5, service.Current.General.PanelHorizontalOffset);
        Assert.Equal(1, service.Current.Behavior.SessionTimeoutMinutes);
        Assert.Equal(1, service.Current.Behavior.RotationIntervalSeconds);
        Assert.Equal("Bash,Edit", service.Current.Behavior.AutoApproveTools);
        Assert.Equal("https://example.invalid/hook", service.Current.Behavior.WebhookUrl);
        Assert.Equal(1, service.Current.Display.MaxVisibleSessions);
        Assert.Equal(300, service.Current.Display.MascotSpeed);
        Assert.Equal(50, service.Current.Display.CollapsedWidthScale);
        Assert.Equal("codex", service.Current.Display.DefaultSource);
        Assert.Equal(100, service.Current.Sound.Volume);
        Assert.Equal(@"C:\sounds\start.wav", service.Current.Sound.CustomPaths["8bit_start"]);
        Assert.True(service.Current.Tray.Enabled);
        Assert.True(service.Current.Remote.AutoConnectEnabled);
        var host = Assert.Single(service.Current.Remote.Hosts);
        Assert.Equal("remote-one", host.Id);
        Assert.Equal("Prod", host.Name);
        Assert.Equal("host.local", host.Host);
        Assert.Equal("zhouh", host.User);
        Assert.Equal(22, host.Port);
        Assert.Equal(@"C:\keys\id_ed25519", host.IdentityFile);
        Assert.Equal("agent.sock", host.SshAuthSock);
        Assert.Equal(1, service.Current.Buddy.SyncIntervalSeconds);
        Assert.Equal(10, service.Current.Buddy.ScreenBrightnessPercent);
        Assert.Equal("left", service.Current.Buddy.ScreenOrientation);
        Assert.Equal("sinoser/CopilotIsland", service.Current.Updates.Repository);
        Assert.Equal("https://example.invalid/releases", service.Current.Updates.FeedUrl);
        Assert.True(service.Current.Updates.IncludePrerelease);
        Assert.Equal(1, service.Current.Updates.CheckTimeoutSeconds);
        var shortcut = Assert.Single(service.Current.Shortcuts);
        Assert.False(shortcut.Enabled);
        Assert.Equal(ShortcutModifiers.Control | ShortcutModifiers.Shift, shortcut.Modifiers);
        Assert.Equal(0x41, shortcut.VirtualKey);
    }

    [Fact]
    public void AddRemoveRemoteHost_UpdatesCountAndSelectsNeighbor()
    {
        var settings = new CopilotIslandSettings
        {
            Remote = new RemoteSettings
            {
                Hosts =
                [
                    new RemoteHostSettings { Id = "one", Name = "One", Host = "one.local", User = "dev" },
                    new RemoteHostSettings { Id = "two", Name = "Two", Host = "two.local", User = "dev" },
                ],
            },
        };
        var viewModel = CreateViewModel(new FixedSettingsService(settings));
        var changedProperties = new List<string>();
        viewModel.PropertyChanged += (_, args) => changedProperties.Add(args.PropertyName!);
        viewModel.SelectedRemoteHost = viewModel.Remote.Hosts[0];

        viewModel.RemoveSelectedRemoteHostCommand.Execute(null);

        Assert.Equal(1, viewModel.RemoteHostCount);
        Assert.Contains(nameof(SettingsWindowViewModel.RemoteHostCount), changedProperties);
        Assert.Equal("Two", Assert.Single(viewModel.Remote.Hosts).Name);
        Assert.Same(viewModel.Remote.Hosts[0], viewModel.SelectedRemoteHost);

        viewModel.AddRemoteHostCommand.Execute(null);

        Assert.Equal(2, viewModel.RemoteHostCount);
        Assert.Same(viewModel.Remote.Hosts[^1], viewModel.SelectedRemoteHost);
        Assert.Equal(22, viewModel.SelectedRemoteHost.Port);
        Assert.True(viewModel.SelectedRemoteHost.AutoConnect);
    }

    [Fact]
    public void AddRemoveAndSave_PersistsCustomCliDefinitions()
    {
        var service = new FixedSettingsService(new CopilotIslandSettings());
        var viewModel = CreateViewModel(service);

        viewModel.AddCustomCliCommand.Execute(null);
        var added = Assert.Single(viewModel.CustomClis);
        added.Name = "  Local CLI  ";
        added.Source = " localcli ";
        added.ConfigPath = @" .localcli\hooks.json ";
        added.Format = " flat ";
        added.ConfigKey = " hooks ";

        viewModel.SaveCommand.Execute(null);

        var saved = Assert.Single(service.Current.Hooks.CustomClis);
        Assert.Equal("Local CLI", saved.Name);
        Assert.Equal("localcli", saved.Source);
        Assert.Equal(@".localcli\hooks.json", saved.ConfigPath);
        Assert.Equal("flat", saved.Format);
        Assert.Equal("hooks", saved.ConfigKey);
    }

    [Fact]
    public void RemoveSelectedCustomCli_SelectsNeighbor()
    {
        var settings = new CopilotIslandSettings
        {
            Hooks = new HookSettings
            {
                CustomClis =
                [
                    new CustomCliDefinition { Name = "One", Source = "one", ConfigPath = @".one\settings.json" },
                    new CustomCliDefinition { Name = "Two", Source = "two", ConfigPath = @".two\settings.json" },
                ],
            },
        };
        var viewModel = CreateViewModel(new FixedSettingsService(settings));
        viewModel.SelectedCustomCli = viewModel.CustomClis[0];

        viewModel.RemoveSelectedCustomCliCommand.Execute(null);

        var remaining = Assert.Single(viewModel.CustomClis);
        Assert.Equal("Two", remaining.Name);
        Assert.Same(remaining, viewModel.SelectedCustomCli);
    }

    [Fact]
    public void Constructor_UsesChineseAsDefaultLanguage()
    {
        var viewModel = CreateViewModel(new FixedSettingsService(new CopilotIslandSettings()));

        Assert.Equal("zh-CN", viewModel.General.AppLanguage);
        Assert.Equal("设置总览", viewModel.Text["SettingsOverview"]);
        Assert.Equal(["zh-CN", "en-US"], viewModel.LanguageChoices.Select(choice => choice.Value));
        Assert.Contains(viewModel.LanguageChoices, choice => choice is { Value: "zh-CN", DisplayName: "中文" });
    }

    [Fact]
    public void Save_WhenLanguageChanges_RefreshesLocalizedTextInOpenViewModel()
    {
        var service = new FixedSettingsService(new CopilotIslandSettings());
        var viewModel = CreateViewModel(service);

        viewModel.General.AppLanguage = "en";
        viewModel.SaveCommand.Execute(null);

        Assert.Equal("en-US", service.Current.General.AppLanguage);
        Assert.Equal("Settings Overview", viewModel.Text["SettingsOverview"]);
        Assert.Equal("Supported custom formats: 9", viewModel.SupportedCustomFormatsText);
        Assert.Contains(viewModel.LanguageChoices, choice => choice is { Value: "zh-CN", DisplayName: "Chinese" });
    }

    private sealed class FixedSettingsService(CopilotIslandSettings settings) : ISettingsService
    {
        public event EventHandler<CopilotIslandSettings>? SettingsChanged;

        public CopilotIslandSettings Current { get; private set; } = settings;

        public CopilotIslandSettings Update(Func<CopilotIslandSettings, CopilotIslandSettings> update)
        {
            Current = update(Current);
            SettingsChanged?.Invoke(this, Current);
            return Current;
        }
    }

    private static SettingsWindowViewModel CreateViewModel(ISettingsService settingsService)
    {
        return new SettingsWindowViewModel(settingsService, new LocalizationService(settingsService), new StubThemeService());
    }

    private sealed class StubThemeService : IThemeService
    {
        public AppTheme Current => AppTheme.Light;

        public event EventHandler<AppTheme>? ThemeChanged;

        public void ApplyInitial() => ThemeChanged?.Invoke(this, Current);

        public void Apply(AppTheme theme)
        {
        }

        public void Toggle()
        {
        }
    }
}
