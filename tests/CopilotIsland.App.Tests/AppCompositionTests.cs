using CopilotIsland.App.Composition;
using CopilotIsland.App.Hosting;
using CopilotIsland.App.Services;
using CopilotIsland.App.Services.Interfaces;
using CopilotIsland.App.ViewModels;
using CopilotIsland.App.Views;
using CopilotIsland.Windows;
using CopilotIsland.Windows.ProviderHooks;
using CopilotIsland.Windows.TerminalActivation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace CopilotIsland.App.Tests;

public sealed class AppCompositionTests
{
    [Fact]
    public void AddCopilotIslandApp_RegistersApplicationServices()
    {
        var configuration = new ConfigurationBuilder().Build();
        var services = new ServiceCollection();

        services.AddLogging();
        services.AddCopilotIslandApp(configuration);

        AssertRegistered<IIslandStateService>(services);
        AssertRegistered<IPromptResponseService>(services);
        AssertRegistered<IOverlayPlacementService>(services);
        AssertRegistered<IOverlayWindowService>(services);
        AssertRegistered<ISettingsService>(services);
        AssertRegistered<IThemeService>(services);
        AssertRegistered<IThemeResourceApplier>(services);
        AssertRegistered<ILocalizationService>(services);
        AssertRegistered<IIslandSoundService>(services);
        AssertRegistered<ISettingsWindowService>(services);
        AssertRegistered<IWindowsProviderHookInstaller>(services);
        AssertRegistered<IHookManagementService>(services);
        AssertRegistered<ITerminalActivationService>(services);
        AssertRegistered<ITerminalVisibilityService>(services);
        AssertRegistered<IDiagnosticsExportService>(services);
        AssertRegistered<IUpdateCheckService>(services);
        AssertRegistered<IApplicationCommandService>(services);
        AssertRegistered<IRemoteMonitoringService>(services);
        AssertRegistered<ISessionDiscoveryService>(services);
        AssertRegistered<ISessionPersistenceService>(services);
        AssertRegistered<IBuddyDeviceService>(services);
        AssertRegistered<IBuddyTransport>(services);
        AssertRegistered<IShortcutService>(services);
        AssertRegistered<ITrayService>(services);
        AssertRegistered<IWindowsTrayIcon>(services);
        AssertRegistered<OverlayViewModel>(services);
        AssertRegistered<MainWindow>(services);
        AssertHosted<ApplicationHostService>(services);
        AssertHosted<IslandBridgeListenerService>(services);
        AssertHosted<OverlayAutoHideService>(services);
        AssertRegistered<SessionPersistenceService>(services);
        AssertRegistered<RemoteHookRelayService>(services);
        AssertRegistered<SessionDiscoveryService>(services);
        AssertRegistered<RemoteMonitoringService>(services);
        AssertRegistered<BuddyDeviceService>(services);
        AssertRegistered<TrayIconService>(services);
        AssertRegistered<GlobalShortcutService>(services);
        Assert.True(
            services.Count(descriptor => descriptor.ServiceType == typeof(IHostedService)) >= 8,
            "Expected App composition to register the hosted runtime services.");
    }

    [Fact]
    public void AddCopilotIslandApp_ResolvesCommandServiceWithoutDiagnosticsCycle()
    {
        var configuration = new ConfigurationBuilder().Build();
        var services = new ServiceCollection();

        services.AddLogging();
        services.AddCopilotIslandApp(configuration);

        using var provider = services.BuildServiceProvider();

        Assert.NotNull(provider.GetRequiredService<IApplicationCommandService>());
    }

    private static void AssertRegistered<TService>(IServiceCollection services)
    {
        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(TService));
    }

    private static void AssertHosted<TService>(IServiceCollection services)
    {
        Assert.Contains(
            services,
            descriptor => descriptor.ServiceType == typeof(IHostedService)
                && descriptor.ImplementationType == typeof(TService));
    }
}
