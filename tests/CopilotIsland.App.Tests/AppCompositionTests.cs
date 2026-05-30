using CopilotIsland.App.Composition;
using CopilotIsland.App.Hosting;
using CopilotIsland.App.Services;
using CopilotIsland.App.Services.Interfaces;
using CopilotIsland.App.ViewModels;
using CopilotIsland.App.Views;
using CopilotIsland.Windows;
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

        using var provider = services.BuildServiceProvider();

        Assert.NotNull(provider.GetRequiredService<IIslandStateService>());
        Assert.NotNull(provider.GetRequiredService<IPromptResponseService>());
        Assert.NotNull(provider.GetRequiredService<IOverlayPlacementService>());
        Assert.NotNull(provider.GetRequiredService<ISettingsService>());
        Assert.NotNull(provider.GetRequiredService<IIslandSoundService>());
        Assert.NotNull(provider.GetRequiredService<ISettingsWindowService>());
        Assert.NotNull(provider.GetRequiredService<IHookManagementService>());
        Assert.NotNull(provider.GetRequiredService<IDiagnosticsExportService>());
        Assert.NotNull(provider.GetRequiredService<IUpdateCheckService>());
        Assert.NotNull(provider.GetRequiredService<IApplicationCommandService>());
        Assert.NotNull(provider.GetRequiredService<IShortcutService>());
        Assert.NotNull(provider.GetRequiredService<ITrayService>());
        Assert.NotNull(provider.GetRequiredService<IWindowsTrayIcon>());
        Assert.NotNull(provider.GetRequiredService<OverlayViewModel>());
        Assert.Contains(
            services,
            descriptor => descriptor.ServiceType == typeof(MainWindow));
        Assert.Contains(
            provider.GetServices<IHostedService>(),
            service => service is ApplicationHostService);
        Assert.Contains(
            provider.GetServices<IHostedService>(),
            service => service is IslandBridgeListenerService);
        Assert.Contains(
            provider.GetServices<IHostedService>(),
            service => service is TrayIconService);
        Assert.Contains(
            provider.GetServices<IHostedService>(),
            service => service is GlobalShortcutService);
    }
}
