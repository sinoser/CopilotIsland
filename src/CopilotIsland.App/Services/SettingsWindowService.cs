using CopilotIsland.App.Services.Interfaces;
using CopilotIsland.App.ViewModels;
using CopilotIsland.App.Views;
using Microsoft.Extensions.Logging;
using WpfApplication = System.Windows.Application;

namespace CopilotIsland.App.Services;

public sealed class SettingsWindowService(
    ISettingsService settingsService,
    ILocalizationService localizationService,
    IThemeService themeService,
    ILogger<SettingsWindowService> logger) : ISettingsWindowService
{
    private SettingsWindow? window;

    public void Show()
    {
        var dispatcher = WpfApplication.Current?.Dispatcher;
        if (dispatcher is null || dispatcher.CheckAccess())
        {
            ShowOnDispatcher();
            return;
        }

        dispatcher.BeginInvoke(ShowOnDispatcher);
    }

    private void ShowOnDispatcher()
    {
        if (window is { IsVisible: true })
        {
            window.Activate();
            return;
        }

        window = new SettingsWindow(
            new SettingsWindowViewModel(settingsService, localizationService, themeService),
            themeService);
        window.Closed += (_, _) => window = null;
        window.Show();
        window.Activate();
        window.UpdateLayout();
        logger.LogInformation("Settings window shown.");
    }
}
