using CopilotIsland.App.Services;
using CopilotIsland.App.Services.Interfaces;
using CopilotIsland.App.Settings;
using CopilotIsland.Core;
using CopilotIsland.Windows;
using Microsoft.Extensions.Logging.Abstractions;

namespace CopilotIsland.App.Tests;

public sealed class TrayIconServiceTests
{
    [Fact]
    public async Task StartAsync_WhenTrayEnabled_ShowsExpectedMenuAndRoutesCommands()
    {
        var trayIcon = new RecordingTrayIcon();
        var commands = new RecordingCommandService();
        var settingsService = new FixedSettingsService(new CopilotIslandSettings { Tray = new TraySettings { Enabled = true } });
        var service = new TrayIconService(
            settingsService,
            new LocalizationService(settingsService),
            commands,
            trayIcon,
            NullLogger<TrayIconService>.Instance);

        await service.StartAsync(CancellationToken.None);

        Assert.True(trayIcon.IsVisible);
        Assert.Equal("CopilotIsland", trayIcon.Text);
        Assert.Collection(
            trayIcon.MenuItems,
            item => AssertMenuItem(item, "显示/隐藏面板", isSeparator: false),
            item => AssertMenuItem(item, "设置...", isSeparator: false),
            item => AssertMenuItem(item, "重新安装 Hooks", isSeparator: false),
            item => AssertMenuItem(item, "导出诊断", isSeparator: false),
            item => AssertMenuItem(item, "检查更新", isSeparator: false),
            item => AssertMenuItem(item, "", isSeparator: true),
            item => AssertMenuItem(item, "退出", isSeparator: false));

        trayIcon.MenuItems[0].Execute!.Invoke();
        trayIcon.MenuItems[1].Execute!.Invoke();
        trayIcon.MenuItems[2].Execute!.Invoke();
        trayIcon.MenuItems[3].Execute!.Invoke();
        trayIcon.MenuItems[4].Execute!.Invoke();
        trayIcon.MenuItems[6].Execute!.Invoke();
        trayIcon.DoubleClick!.Invoke();

        Assert.Equal(
            ["toggle-panel", "settings", "reinstall-hooks", "export-diagnostics", "check-updates", "quit", "toggle-panel"],
            commands.Calls);
    }

    [Fact]
    public async Task StartAsync_WhenTrayDisabled_DoesNotShowTrayIcon()
    {
        var trayIcon = new RecordingTrayIcon();
        var settingsService = new FixedSettingsService(new CopilotIslandSettings { Tray = new TraySettings { Enabled = false } });
        var service = new TrayIconService(
            settingsService,
            new LocalizationService(settingsService),
            new RecordingCommandService(),
            trayIcon,
            NullLogger<TrayIconService>.Instance);

        await service.StartAsync(CancellationToken.None);

        Assert.False(trayIcon.IsVisible);
        Assert.Empty(trayIcon.MenuItems);
    }

    [Fact]
    public async Task StopAsync_HidesTrayIcon()
    {
        var trayIcon = new RecordingTrayIcon();
        var settingsService = new FixedSettingsService(new CopilotIslandSettings { Tray = new TraySettings { Enabled = true } });
        var service = new TrayIconService(
            settingsService,
            new LocalizationService(settingsService),
            new RecordingCommandService(),
            trayIcon,
            NullLogger<TrayIconService>.Instance);

        await service.StartAsync(CancellationToken.None);
        await service.StopAsync(CancellationToken.None);

        Assert.False(trayIcon.IsVisible);
        Assert.True(trayIcon.HideCalled);
    }

    [Fact]
    public async Task StartAsync_WhenLanguageEnglish_ShowsEnglishMenu()
    {
        var trayIcon = new RecordingTrayIcon();
        var settingsService = new FixedSettingsService(new CopilotIslandSettings
        {
            General = new GeneralSettings { AppLanguage = "en-US" },
            Tray = new TraySettings { Enabled = true },
        });
        var service = new TrayIconService(
            settingsService,
            new LocalizationService(settingsService),
            new RecordingCommandService(),
            trayIcon,
            NullLogger<TrayIconService>.Instance);

        await service.StartAsync(CancellationToken.None);

        Assert.Collection(
            trayIcon.MenuItems,
            item => AssertMenuItem(item, "Show/Hide Panel", isSeparator: false),
            item => AssertMenuItem(item, "Settings...", isSeparator: false),
            item => AssertMenuItem(item, "Reinstall Hooks", isSeparator: false),
            item => AssertMenuItem(item, "Export Diagnostics", isSeparator: false),
            item => AssertMenuItem(item, "Check Updates", isSeparator: false),
            item => AssertMenuItem(item, "", isSeparator: true),
            item => AssertMenuItem(item, "Quit", isSeparator: false));
    }

    private static void AssertMenuItem(WindowsTrayMenuItem item, string text, bool isSeparator)
    {
        Assert.Equal(text, item.Text);
        Assert.Equal(isSeparator, item.IsSeparator);
    }

    private sealed class RecordingTrayIcon : IWindowsTrayIcon
    {
        public bool HideCalled { get; private set; }

        public bool IsVisible { get; private set; }

        public string? Text { get; private set; }

        public IReadOnlyList<WindowsTrayMenuItem> MenuItems { get; private set; } = [];

        public Action? DoubleClick { get; private set; }

        public void Show(string text, IReadOnlyList<WindowsTrayMenuItem> menuItems, Action onDoubleClick)
        {
            IsVisible = true;
            Text = text;
            MenuItems = menuItems;
            DoubleClick = onDoubleClick;
        }

        public void Hide()
        {
            HideCalled = true;
            IsVisible = false;
            Text = null;
            MenuItems = [];
            DoubleClick = null;
        }

        public void Dispose()
        {
            Hide();
        }
    }

    private sealed class RecordingCommandService : IApplicationCommandService
    {
        public List<string> Calls { get; } = [];

        public void Execute(ShortcutAction action)
        {
            Calls.Add($"execute:{action}");
        }

        public void ResolveApproval(string sessionId, ApprovalDecision decision)
        {
            Calls.Add($"approval:{sessionId}:{decision}");
        }

        public void ResolveQuestion(string sessionId, IReadOnlyList<string> selectedOptions, string? freeText, bool skipped)
        {
            Calls.Add($"question:{sessionId}:{skipped}");
        }

        public void TogglePanel()
        {
            Calls.Add("toggle-panel");
        }

        public void ToggleSound()
        {
            Calls.Add("toggle-sound");
        }

        public void ShowSettings()
        {
            Calls.Add("settings");
        }

        public void ReinstallHooks()
        {
            Calls.Add("reinstall-hooks");
        }

        public void ExportDiagnostics()
        {
            Calls.Add("export-diagnostics");
        }

        public void CheckForUpdates()
        {
            Calls.Add("check-updates");
        }

        public void Quit()
        {
            Calls.Add("quit");
        }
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
}
