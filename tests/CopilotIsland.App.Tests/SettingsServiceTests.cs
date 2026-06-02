using System.IO;
using CopilotIsland.App.Options;
using CopilotIsland.App.Services;
using CopilotIsland.App.Settings;
using Microsoft.Extensions.Logging.Abstractions;
using OptionsFactory = Microsoft.Extensions.Options.Options;

namespace CopilotIsland.App.Tests;

public sealed class SettingsServiceTests
{
    [Fact]
    public void Current_WhenFileDoesNotExist_UsesReferenceDefaults()
    {
        var service = CreateService(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "settings.json"));

        var settings = service.Current;

        Assert.False(settings.Sound.Enabled);
        Assert.Equal(50, settings.Sound.Volume);
        Assert.True(settings.Sound.TaskComplete);
        Assert.True(settings.Behavior.HideWhenNoSession);
        Assert.True(settings.Behavior.SmartSuppress);
        Assert.True(settings.Behavior.AutoExpandOnCompletion);
        Assert.Equal("claude", settings.Display.DefaultSource);
        Assert.True(settings.Hooks.AutoRepairEnabled);
        Assert.Contains("codex", settings.Hooks.EnabledSources);
        Assert.True(settings.Remote.AutoConnectEnabled);
        Assert.Empty(settings.Remote.Hosts);
        Assert.False(settings.Buddy.Enabled);
        Assert.Equal(70, settings.Buddy.ScreenBrightnessPercent);
    }

    [Fact]
    public void Update_PersistsSettingsAndRaisesSettingsChanged()
    {
        var filePath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "settings.json");
        var service = CreateService(filePath);
        CopilotIslandSettings? changedSettings = null;
        service.SettingsChanged += (_, settings) => changedSettings = settings;

        var updated = service.Update(settings => settings with
        {
            Sound = settings.Sound with
            {
                Enabled = true,
                Volume = 25,
            },
            Remote = settings.Remote with
            {
                Hosts =
                [
                    new RemoteHostSettings
                    {
                        Name = "build-box",
                        Host = "remote.example.test",
                        User = "dev",
                        Port = 2222,
                    },
                ],
            },
        });
        var reloaded = CreateService(filePath);

        Assert.True(updated.Sound.Enabled);
        Assert.Equal(25, updated.Sound.Volume);
        Assert.Same(updated, changedSettings);
        Assert.True(reloaded.Current.Sound.Enabled);
        Assert.Equal(25, reloaded.Current.Sound.Volume);
        var host = Assert.Single(reloaded.Current.Remote.Hosts);
        Assert.Equal("build-box", host.Name);
        Assert.Equal(2222, host.Port);
    }

    [Fact]
    public void ShortcutDefaults_MatchWindowsShortcutContract()
    {
        var bindings = ShortcutDefaults.CreateDefaultBindings();

        var toggle = Assert.Single(bindings, binding => binding.Action == ShortcutAction.TogglePanel);
        Assert.True(toggle.Enabled);
        Assert.Equal(ShortcutModifiers.Control | ShortcutModifiers.Shift, toggle.Modifiers);
        Assert.Equal(ShortcutDefaults.KeyI, toggle.VirtualKey);
        Assert.Contains(bindings, binding => binding.Action == ShortcutAction.Approve && !binding.Enabled);
        Assert.Contains(bindings, binding => binding.Action == ShortcutAction.JumpToTerminal && !binding.Enabled);
    }

    private static SettingsService CreateService(string filePath)
    {
        return new SettingsService(
            OptionsFactory.Create(new SettingsStoreOptions
            {
                FilePath = filePath,
            }),
            NullLogger<SettingsService>.Instance);
    }
}
