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
        var service = new TrayIconService(
            new FixedSettingsService(new CopilotIslandSettings { Tray = new TraySettings { Enabled = true } }),
            commands,
            trayIcon,
            NullLogger<TrayIconService>.Instance);

        await service.StartAsync(CancellationToken.None);

        Assert.True(trayIcon.IsVisible);
        Assert.Equal("CopilotIsland", trayIcon.Text);
        Assert.Collection(
            trayIcon.MenuItems,
            item => AssertMenuItem(item, "Settings...", isSeparator: false),
            item => AssertMenuItem(item, "Reinstall Hooks", isSeparator: false),
            item => AssertMenuItem(item, "Export Diagnostics", isSeparator: false),
            item => AssertMenuItem(item, "Check Updates", isSeparator: false),
            item => AssertMenuItem(item, "", isSeparator: true),
            item => AssertMenuItem(item, "Quit", isSeparator: false));

        trayIcon.MenuItems[0].Execute!.Invoke();
        trayIcon.MenuItems[1].Execute!.Invoke();
        trayIcon.MenuItems[2].Execute!.Invoke();
        trayIcon.MenuItems[3].Execute!.Invoke();
        trayIcon.MenuItems[5].Execute!.Invoke();
        trayIcon.DoubleClick!.Invoke();

        Assert.Equal(
            ["settings", "reinstall-hooks", "export-diagnostics", "check-updates", "quit", "toggle-panel"],
            commands.Calls);
    }

    [Fact]
    public async Task StartAsync_WhenTrayDisabled_DoesNotShowTrayIcon()
    {
        var trayIcon = new RecordingTrayIcon();
        var service = new TrayIconService(
            new FixedSettingsService(new CopilotIslandSettings { Tray = new TraySettings { Enabled = false } }),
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
        var service = new TrayIconService(
            new FixedSettingsService(new CopilotIslandSettings { Tray = new TraySettings { Enabled = true } }),
            new RecordingCommandService(),
            trayIcon,
            NullLogger<TrayIconService>.Instance);

        await service.StartAsync(CancellationToken.None);
        await service.StopAsync(CancellationToken.None);

        Assert.False(trayIcon.IsVisible);
        Assert.True(trayIcon.HideCalled);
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
