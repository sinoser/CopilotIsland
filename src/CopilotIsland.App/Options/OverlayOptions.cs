using System.ComponentModel.DataAnnotations;

namespace CopilotIsland.App.Options;

public sealed class OverlayOptions
{
    public const string SectionName = "Overlay";

    [Range(320, 2048)]
    public double ExpandedWidth { get; init; } = 620;

    [Range(320, 2048)]
    public double MinimumWidth { get; init; } = 420;

    [Range(0, 400)]
    public double HorizontalMargin { get; init; } = 40;

    [Range(240, 1400)]
    public double Height { get; init; } = 560;
}
