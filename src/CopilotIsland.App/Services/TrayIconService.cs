using CopilotIsland.App.Services.Interfaces;
using CopilotIsland.Windows;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace CopilotIsland.App.Services;

public sealed class TrayIconService(
    ISettingsService settingsService,
    ILocalizationService localizationService,
    IApplicationCommandService commandService,
    IWindowsTrayIcon trayIcon,
    ILogger<TrayIconService> logger) : ITrayService, IHostedService, IDisposable
{
    private bool disposed;

    public bool IsVisible => trayIcon.IsVisible;

    public Task StartAsync(CancellationToken cancellationToken)
    {
        var dispatcher = System.Windows.Application.Current?.Dispatcher;
        if (dispatcher is null || dispatcher.CheckAccess())
        {
            StartOnDispatcher();
        }
        else
        {
            dispatcher.Invoke(StartOnDispatcher);
        }

        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        var dispatcher = System.Windows.Application.Current?.Dispatcher;
        if (dispatcher is null || dispatcher.CheckAccess())
        {
            StopOnDispatcher();
        }
        else
        {
            dispatcher.Invoke(StopOnDispatcher);
        }

        return Task.CompletedTask;
    }

    public void Dispose()
    {
        if (disposed)
        {
            return;
        }

        StopOnDispatcher();
        disposed = true;
    }

    private void StartOnDispatcher()
    {
        if (!settingsService.Current.Tray.Enabled)
        {
            logger.LogInformation("Tray icon service is disabled by settings.");
            return;
        }

        trayIcon.Show("CopilotIsland", CreateMenu(), commandService.ShowSettings);
        logger.LogInformation("Tray icon service started.");
    }

    private void StopOnDispatcher()
    {
        trayIcon.Hide();
        logger.LogInformation("Tray icon service stopped.");
    }

    private IReadOnlyList<WindowsTrayMenuItem> CreateMenu()
    {
        return
        [
            new WindowsTrayMenuItem(localizationService.Text(AppText.TrayTogglePanel), commandService.TogglePanel),
            new WindowsTrayMenuItem(localizationService.Text(AppText.TraySettings), commandService.ShowSettings),
            new WindowsTrayMenuItem(localizationService.Text(AppText.TrayReinstallHooks), commandService.ReinstallHooks),
            new WindowsTrayMenuItem(localizationService.Text(AppText.TrayExportDiagnostics), commandService.ExportDiagnostics),
            new WindowsTrayMenuItem(localizationService.Text(AppText.TrayCheckUpdates), commandService.CheckForUpdates),
            WindowsTrayMenuItem.Separator(),
            new WindowsTrayMenuItem(localizationService.Text(AppText.TrayQuit), commandService.Quit),
        ];
    }
}
