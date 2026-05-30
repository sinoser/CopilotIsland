using CopilotIsland.App.Views;
using CopilotIsland.App.Services.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace CopilotIsland.App.Hosting;

public sealed class ApplicationHostService(
    IServiceProvider serviceProvider,
    IIslandSoundService soundService,
    ILogger<ApplicationHostService> logger) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken)
    {
        var overlay = serviceProvider.GetRequiredService<MainWindow>();
        System.Windows.Application.Current.MainWindow = overlay;

        overlay.Show();
        overlay.Activate();
        soundService.PlayBoot();

        logger.LogInformation("Copilot Island overlay window started.");
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        logger.LogInformation("Copilot Island application host stopped.");
        return Task.CompletedTask;
    }
}
