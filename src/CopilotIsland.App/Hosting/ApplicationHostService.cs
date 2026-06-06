using CopilotIsland.App.Services.Interfaces;
using CopilotIsland.Core;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Windows.Interop;
using System.Windows.Media;

namespace CopilotIsland.App.Hosting;

public sealed class ApplicationHostService(
    IOverlayWindowService overlayWindowService,
    IIslandStateService stateService,
    ISettingsService settingsService,
    IIslandSoundService soundService,
    ISettingsWindowService settingsWindowService,
    IThemeService themeService,
    IConfiguration configuration,
    ILogger<ApplicationHostService> logger) : IHostedService
{
    private const string CaptureTargetConfigurationKey = "COPILOTISLAND_CAPTURE_TARGET";
    private const string SurfaceConfigurationKey = "COPILOTISLAND_SURFACE";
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

        themeService.ApplyInitial();

        var initialState = stateService.GetCurrentState();
        var shouldShowOverlay = ShouldShowOverlayOnStartup(initialState, shouldShowSettingsCapture);
        if (shouldShowOverlay)
        {
            overlayWindowService.Show();
        }

        soundService.PlayBoot();

        if (shouldShowSettingsCapture)
        {
            ShowSettingsWindow();
            logger.LogInformation(
                "Queued settings window startup for {ConfigurationKey}={CaptureTarget}.",
                CaptureTargetConfigurationKey,
                SettingsCaptureTarget);
        }

        logger.LogInformation(
            "Copilot Island runtime started with overlay {OverlayStartupVisibility}.",
            shouldShowOverlay ? "visible" : "hidden");
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        logger.LogInformation("Copilot Island application host stopped.");
        return Task.CompletedTask;
    }

    private bool ShouldShowOverlayOnStartup(IslandViewState state, bool shouldShowSettingsCapture)
    {
        if (shouldShowSettingsCapture || HasExplicitSurfaceFixture)
        {
            return true;
        }

        return !settingsService.Current.Behavior.HideWhenNoSession || HasUserVisibleActivity(state);
    }

    private bool HasExplicitSurfaceFixture =>
        !string.IsNullOrWhiteSpace(configuration[SurfaceConfigurationKey]);

    private static bool HasUserVisibleActivity(IslandViewState state)
    {
        return state.Sessions.Count > 0
            || state.PendingApproval is not null
            || state.PendingQuestion is not null
            || state.CompletedSessionId is not null;
    }

    private void ShowSettingsWindow()
    {
        var dispatcher = System.Windows.Application.Current?.Dispatcher;
        if (dispatcher is null || dispatcher.CheckAccess())
        {
            settingsWindowService.Show();
            return;
        }

        dispatcher.BeginInvoke((Action)settingsWindowService.Show);
    }
}
