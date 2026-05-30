using CopilotIsland.App.Hosting;
using CopilotIsland.App.Options;
using CopilotIsland.App.Services;
using CopilotIsland.App.Services.Interfaces;
using CopilotIsland.App.ViewModels;
using CopilotIsland.App.Views;
using CopilotIsland.Windows;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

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

        services.AddHostedService<ApplicationHostService>();
        services.AddHostedService<IslandBridgeListenerService>();
        services.AddSingleton<IIslandStateService, IslandStateService>();
        services.AddSingleton<IPromptResponseService, PromptResponseService>();
        services.AddSingleton<IOverlayPlacementService, OverlayPlacementService>();
        services.AddSingleton<ISettingsService, SettingsService>();
        services.AddSingleton<IIslandSoundService, IslandSoundService>();
        services.AddSingleton<ISettingsWindowService, SettingsWindowService>();
        services.AddSingleton<IHookManagementService, HookManagementService>();
        services.AddSingleton<IDiagnosticsExportService, DiagnosticsExportService>();
        services.AddSingleton<IUpdateCheckService, UpdateCheckService>();
        services.AddSingleton<IApplicationCommandService, ApplicationCommandService>();
        services.AddSingleton<IWindowsTrayIcon, WindowsTrayIcon>();
        services.AddSingleton<TrayIconService>();
        services.AddSingleton<ITrayService>(provider => provider.GetRequiredService<TrayIconService>());
        services.AddHostedService(provider => provider.GetRequiredService<TrayIconService>());
        services.AddSingleton<GlobalShortcutService>();
        services.AddSingleton<IShortcutService>(provider => provider.GetRequiredService<GlobalShortcutService>());
        services.AddHostedService(provider => provider.GetRequiredService<GlobalShortcutService>());
        services.AddSingleton<OverlayViewModel>();
        services.AddSingleton<MainWindow>();

        return services;
    }
}
