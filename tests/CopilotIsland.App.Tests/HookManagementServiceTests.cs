using CopilotIsland.App.Services;
using CopilotIsland.App.Services.Interfaces;
using CopilotIsland.App.Settings;
using CopilotIsland.Windows.ProviderHooks;
using Microsoft.Extensions.Logging.Abstractions;

namespace CopilotIsland.App.Tests;

public sealed class HookManagementServiceTests
{
    [Fact]
    public void Reinstall_PassesEnabledCustomCliProvidersToInstaller()
    {
        var settings = new CopilotIslandSettings
        {
            Hooks = new HookSettings
            {
                EnabledSources = ["claude"],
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
                    new CustomCliDefinition
                    {
                        Enabled = false,
                        Name = "Disabled CLI",
                        Source = "disabled-cli",
                        ConfigPath = @".disabled\settings.json",
                        Format = "nested",
                        ConfigKey = "hooks",
                    },
                ],
            },
        };
        var installer = new RecordingHookInstaller();
        var service = new HookManagementService(
            new FixedSettingsService(settings),
            installer,
            NullLogger<HookManagementService>.Instance);

        service.Reinstall();

        var options = Assert.IsType<WindowsHookInstallerOptions>(installer.Options);
        Assert.Contains(options.EnabledSources!, source => source == "claude");
        Assert.Contains(options.EnabledSources!, source => source == "mycli");
        var customProvider = Assert.Single(options.CustomProviders!);
        Assert.Equal("My CLI", customProvider.Name);
        Assert.Equal("mycli", customProvider.Source);
        Assert.Equal(WindowsHookFormat.Nested, customProvider.Format);
    }

    private sealed class RecordingHookInstaller : IWindowsProviderHookInstaller
    {
        public WindowsHookInstallerOptions? Options { get; private set; }

        public WindowsHookInstallReport Reinstall(WindowsHookInstallerOptions options)
        {
            Options = options;
            return new WindowsHookInstallReport([]);
        }

        public WindowsHookInstallReport VerifyAndRepair(WindowsHookInstallerOptions options)
        {
            Options = options;
            return new WindowsHookInstallReport([]);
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
