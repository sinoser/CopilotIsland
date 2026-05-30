using System.Windows;
using System.Windows.Interop;
using CopilotIsland.App.Options;
using CopilotIsland.App.Services.Interfaces;
using CopilotIsland.Windows;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CopilotIsland.App.Services;

public sealed class OverlayPlacementService(
    IOptions<OverlayOptions> options,
    ILogger<OverlayPlacementService> logger) : IOverlayPlacementService
{
    private readonly OverlayOptions options = options.Value;

    public void Place(Window window)
    {
        var handle = new WindowInteropHelper(window).Handle;
        var monitor = PrimaryMonitor.FromWindow(handle);
        var transform = PresentationSource.FromVisual(window)?.CompositionTarget?.TransformFromDevice
            ?? System.Windows.Media.Matrix.Identity;
        var workArea = monitor.WorkArea;
        workArea.Transform(transform);

        window.MaxWidth = Math.Max(320, workArea.Width - 24);
        window.MaxHeight = Math.Max(320, workArea.Height);

        if (window.Width > window.MaxWidth)
        {
            window.Width = window.MaxWidth;
        }

        if (window.Height > window.MaxHeight)
        {
            window.Height = window.MaxHeight;
        }

        window.Left = workArea.Left + ((workArea.Width - window.Width) / 2);
        window.Top = workArea.Top;

        logger.LogDebug(
            "Placed overlay at Left={Left}, Top={Top}, Width={Width}, Height={Height}",
            window.Left,
            window.Top,
            window.Width,
            window.Height);
    }
}
