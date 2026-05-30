using CopilotIsland.App.Services.Interfaces;
using CopilotIsland.Windows;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace CopilotIsland.App.Services;

public sealed class TrayIconService(
    ISettingsService settingsService,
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

        trayIcon.Show("CopilotIsland", CreateMenu(), commandService.TogglePanel);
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
            new WindowsTrayMenuItem("Settings...", commandService.ShowSettings),
            new WindowsTrayMenuItem("Reinstall Hooks", commandService.ReinstallHooks),
            new WindowsTrayMenuItem("Export Diagnostics", commandService.ExportDiagnostics),
            new WindowsTrayMenuItem("Check Updates", commandService.CheckForUpdates),
            WindowsTrayMenuItem.Separator(),
            new WindowsTrayMenuItem("Quit", commandService.Quit),
        ];
    }
}
