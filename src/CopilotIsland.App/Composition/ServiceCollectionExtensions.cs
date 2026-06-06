using CopilotIsland.App.Hosting;
using CopilotIsland.App.Options;
using CopilotIsland.App.Services;
using CopilotIsland.App.Services.Interfaces;
using CopilotIsland.App.ViewModels;
using CopilotIsland.App.Views;
using CopilotIsland.Windows;
using CopilotIsland.Windows.ProviderHooks;
using CopilotIsland.Windows.TerminalActivation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace CopilotIsland.App.Composition;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddCopilotIslandApp(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddSingleton(configuration);

        services.AddOptions<OverlayOptions>()
            .Bind(configuration.GetSection(OverlayOptions.SectionName))
            .ValidateDataAnnotations();

        services.AddOptions<SettingsStoreOptions>()
            .Bind(configuration.GetSection(SettingsStoreOptions.SectionName));

        services.AddSingleton<BridgeEventDispatcher>();
        services.AddSingleton<IIslandStateService, IslandStateService>();
        services.AddSingleton<IPromptResponseService, PromptResponseService>();
        services.AddSingleton<IOverlayPlacementService, OverlayPlacementService>();
        services.AddSingleton<ISettingsService, SettingsService>();
        services.AddSingleton<ILocalizationService, LocalizationService>();
        services.AddSingleton<IThemeResourceApplier, ThemeResourceApplier>();
        services.AddSingleton<IThemeService, ThemeService>();
        services.AddSingleton<IIslandSoundService, IslandSoundService>();
        services.AddSingleton<OverlayWindowService>();
        services.AddSingleton<IOverlayWindowService>(provider => provider.GetRequiredService<OverlayWindowService>());
        services.AddSingleton<ISettingsWindowService, SettingsWindowService>();
        services.AddSingleton<IWindowsProviderHookInstaller, WindowsProviderHookInstaller>();
        services.AddSingleton<IHookManagementService, HookManagementService>();
        services.AddSingleton<ITerminalActivationService, WindowsTerminalActivationService>();
        services.AddSingleton<ITerminalVisibilityService, WindowsTerminalVisibilityService>();
        services.AddSingleton<IDiagnosticsExportService, DiagnosticsExportService>();
        services.AddSingleton<IUpdateCheckService>(provider => new UpdateCheckService(
            provider.GetRequiredService<ISettingsService>(),
            provider.GetRequiredService<ILogger<UpdateCheckService>>()));
        services.AddSingleton<IApplicationCommandService, ApplicationCommandService>();
        services.AddSingleton<SessionPersistenceService>();
        services.AddSingleton<ISessionPersistenceService>(provider => provider.GetRequiredService<SessionPersistenceService>());
        services.AddHostedService(provider => provider.GetRequiredService<SessionPersistenceService>());
        services.AddHostedService<ApplicationHostService>();
        services.AddHostedService<IslandBridgeListenerService>();
        services.AddSingleton<RemoteHookRelayService>();
        services.AddHostedService(provider => provider.GetRequiredService<RemoteHookRelayService>());
        services.AddSingleton<SessionDiscoveryService>();
        services.AddSingleton<ISessionDiscoveryService>(provider => provider.GetRequiredService<SessionDiscoveryService>());
        services.AddHostedService(provider => provider.GetRequiredService<SessionDiscoveryService>());
        services.AddSingleton<RemoteMonitoringService>();
        services.AddSingleton<IRemoteMonitoringService>(provider => provider.GetRequiredService<RemoteMonitoringService>());
        services.AddHostedService(provider => provider.GetRequiredService<RemoteMonitoringService>());
        services.AddSingleton<IBuddyTransport, BuddyTransport>();
        services.AddSingleton<BuddyDeviceService>();
        services.AddSingleton<IBuddyDeviceService>(provider => provider.GetRequiredService<BuddyDeviceService>());
        services.AddHostedService(provider => provider.GetRequiredService<BuddyDeviceService>());
        services.AddSingleton<IWindowsTrayIcon, WindowsTrayIcon>();
        services.AddSingleton<TrayIconService>();
        services.AddSingleton<ITrayService>(provider => provider.GetRequiredService<TrayIconService>());
        services.AddHostedService(provider => provider.GetRequiredService<TrayIconService>());
        services.AddHostedService<OverlayAutoHideService>();
        services.AddSingleton<GlobalShortcutService>();
        services.AddSingleton<IShortcutService>(provider => provider.GetRequiredService<GlobalShortcutService>());
        services.AddHostedService(provider => provider.GetRequiredService<GlobalShortcutService>());
        services.AddSingleton<OverlayViewModel>();
        services.AddSingleton<MainWindow>();

        return services;
    }
}
