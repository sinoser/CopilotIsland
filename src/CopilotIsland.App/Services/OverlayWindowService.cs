using CopilotIsland.App.Services.Interfaces;
using CopilotIsland.App.Views;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using WpfApplication = System.Windows.Application;

namespace CopilotIsland.App.Services;

public sealed class OverlayWindowService(
    IServiceProvider serviceProvider,
    ILogger<OverlayWindowService> logger) : IOverlayWindowService
{
    public bool IsVisible => CurrentWindow?.IsVisible == true;

    public void Show()
    {
        RunOnDispatcher(() =>
        {
            var window = GetOrCreateWindow();
            if (!window.IsVisible)
            {
                window.Show();
            }

            window.Activate();
            logger.LogDebug("Overlay window shown.");
        });
    }

    public void Hide()
    {
        RunOnDispatcher(() =>
        {
            var window = CurrentWindow;
            if (window is null || !window.IsVisible)
            {
                return;
            }

            window.Hide();
            logger.LogDebug("Overlay window hidden.");
        });
    }

    public void Toggle()
    {
        if (IsVisible)
        {
            Hide();
            return;
        }

        Show();
    }

    private MainWindow GetOrCreateWindow()
    {
        if (CurrentWindow is { } existing)
        {
            return existing;
        }

        var window = serviceProvider.GetRequiredService<MainWindow>();
        if (WpfApplication.Current is not null)
        {
            WpfApplication.Current.MainWindow = window;
        }

        return window;
    }

    private static MainWindow? CurrentWindow => WpfApplication.Current?.MainWindow as MainWindow;

    private static void RunOnDispatcher(Action action)
    {
        var dispatcher = WpfApplication.Current?.Dispatcher;
        if (dispatcher is null || dispatcher.CheckAccess())
        {
            action();
            return;
        }

        dispatcher.Invoke(action);
    }
}
