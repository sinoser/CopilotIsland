using CopilotIsland.App.Views;
using CopilotIsland.App.Services.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Windows.Media;
using System.Windows.Interop;

namespace CopilotIsland.App.Hosting;

public sealed class ApplicationHostService(
    IServiceProvider serviceProvider,
    IIslandSoundService soundService,
    ISettingsWindowService settingsWindowService,
    IConfiguration configuration,
    ILogger<ApplicationHostService> logger) : IHostedService
{
    private const string CaptureTargetConfigurationKey = "COPILOTISLAND_CAPTURE_TARGET";
    private const string SettingsCaptureTarget = "settings";

    public Task StartAsync(CancellationToken cancellationToken)
    {
        var shouldShowSettingsCapture = string.Equals(
            configuration[CaptureTargetConfigurationKey],
            SettingsCaptureTarget,
            StringComparison.OrdinalIgnoreCase);
        if (shouldShowSettingsCapture)
        {
            RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly;
        }

        var overlay = serviceProvider.GetRequiredService<MainWindow>();
        System.Windows.Application.Current.MainWindow = overlay;

        overlay.Show();
        overlay.Activate();
        soundService.PlayBoot();

        if (shouldShowSettingsCapture)
        {
            overlay.Dispatcher.BeginInvoke((Action)settingsWindowService.Show);
            logger.LogInformation(
                "Queued settings window startup for {ConfigurationKey}={CaptureTarget}.",
                CaptureTargetConfigurationKey,
                SettingsCaptureTarget);
        }

        logger.LogInformation("Copilot Island overlay window started.");
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        logger.LogInformation("Copilot Island application host stopped.");
        return Task.CompletedTask;
    }
}
