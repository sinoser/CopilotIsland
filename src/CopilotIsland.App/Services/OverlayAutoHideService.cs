using CopilotIsland.App.Services.Interfaces;
using CopilotIsland.Core;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace CopilotIsland.App.Services;

public sealed class OverlayAutoHideService(
    ISettingsService settingsService,
    IIslandStateService stateService,
    IOverlayWindowService overlayWindowService,
    IConfiguration configuration,
    ILogger<OverlayAutoHideService> logger) : IHostedService
{
    private const string SurfaceConfigurationKey = "COPILOTISLAND_SURFACE";

    private bool autoHidden;

    public Task StartAsync(CancellationToken cancellationToken)
    {
        settingsService.SettingsChanged += OnSettingsChanged;
        stateService.StateChanged += OnStateChanged;
        ApplyVisibility(stateService.GetCurrentState());
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        settingsService.SettingsChanged -= OnSettingsChanged;
        stateService.StateChanged -= OnStateChanged;
        return Task.CompletedTask;
    }

    private void OnSettingsChanged(object? sender, Settings.CopilotIslandSettings settings)
    {
        ApplyVisibility(stateService.GetCurrentState());
    }

    private void OnStateChanged(object? sender, IslandViewState state)
    {
        ApplyVisibility(state);
    }

    private void ApplyVisibility(IslandViewState state)
    {
        if (HasExplicitSurfaceFixture)
        {
            return;
        }

        if (!settingsService.Current.Behavior.HideWhenNoSession)
        {
            if (autoHidden)
            {
                overlayWindowService.Show();
                autoHidden = false;
                logger.LogInformation("Overlay restored because hide-when-no-session was disabled.");
            }

            return;
        }

        if (ShouldHide(state))
        {
            if (overlayWindowService.IsVisible)
            {
                overlayWindowService.Hide();
            }

            autoHidden = true;
            logger.LogDebug("Overlay auto-hidden because there are no sessions.");
            return;
        }

        if (!overlayWindowService.IsVisible)
        {
            overlayWindowService.Show();
        }

        autoHidden = false;
        logger.LogDebug("Overlay restored because session activity is available.");
    }

    private static bool ShouldHide(IslandViewState state)
    {
        return state.Sessions.Count == 0
            && state.PendingApproval is null
            && state.PendingQuestion is null
            && state.CompletedSessionId is null;
    }

    private bool HasExplicitSurfaceFixture =>
        !string.IsNullOrWhiteSpace(configuration[SurfaceConfigurationKey]);
}
