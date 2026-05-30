using System.Windows;
using System.ComponentModel;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using CopilotIsland.App.Services.Interfaces;
using CopilotIsland.App.ViewModels;
using CopilotIsland.Core;

namespace CopilotIsland.App.Views;

public partial class MainWindow : Window
{
    private readonly IOverlayPlacementService placementService;
    private readonly OverlayViewModel viewModel;
    private bool sourceInitialized;
    private bool contentRendered;
    private bool wasExpandedSurface;

    public MainWindow(OverlayViewModel viewModel, IOverlayPlacementService placementService)
    {
        this.placementService = placementService;
        this.viewModel = viewModel;

        InitializeComponent();
        DataContext = viewModel;
        wasExpandedSurface = IsExpandedSurface(viewModel.Surface.Kind);

        ApplyViewModelBounds(animate: false);
        viewModel.PropertyChanged += OnViewModelPropertyChanged;
        SourceInitialized += OnSourceInitialized;
        ContentRendered += OnContentRendered;
        SizeChanged += OnSizeChanged;
        MouseEnter += OnMouseEnter;
        MouseLeave += OnMouseLeave;
    }

    protected override void OnClosed(EventArgs e)
    {
        viewModel.PropertyChanged -= OnViewModelPropertyChanged;
        MouseEnter -= OnMouseEnter;
        MouseLeave -= OnMouseLeave;
        base.OnClosed(e);
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(OverlayViewModel.PanelWidth))
        {
            ApplyViewModelBounds(contentRendered);
        }

        if (e.PropertyName is nameof(OverlayViewModel.Surface))
        {
            AnimateSurfaceTransition();
        }
    }

    private void ApplyViewModelBounds(bool animate)
    {
        var targetWidth = viewModel.PanelWidth;
        if (!animate)
        {
            Width = targetWidth;
            IslandRoot.Width = targetWidth;
            IslandChrome.Width = targetWidth;
            return;
        }

        var duration = IslandAnimationTokens.Duration(
            this,
            IsExpandedSurface(viewModel.Surface.Kind)
                ? IslandAnimationTokens.OpenDurationKey
                : IslandAnimationTokens.CloseDurationKey,
            TimeSpan.FromMilliseconds(240));
        var easing = IslandAnimationTokens.Easing(
            this,
            IsExpandedSurface(viewModel.Surface.Kind)
                ? IslandAnimationTokens.OpenEaseKey
                : IslandAnimationTokens.CloseEaseKey);

        IslandAnimationTokens.AnimateDouble(this, WidthProperty, ActualWidth, targetWidth, duration, easing);
        IslandAnimationTokens.AnimateDouble(IslandRoot, WidthProperty, IslandRoot.ActualWidth, targetWidth, duration, easing);
        IslandAnimationTokens.AnimateDouble(IslandChrome, WidthProperty, IslandChrome.ActualWidth, targetWidth, duration, easing);
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        sourceInitialized = true;
        PositionOverlay();
    }

    private void OnContentRendered(object? sender, EventArgs e)
    {
        contentRendered = true;
        PositionOverlay();
    }

    private void OnSizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (sourceInitialized)
        {
            PositionOverlay();
        }
    }

    private void OnMouseEnter(object sender, System.Windows.Input.MouseEventArgs e)
    {
        viewModel.BeginPointerHover();
    }

    private void OnMouseLeave(object sender, System.Windows.Input.MouseEventArgs e)
    {
        viewModel.EndPointerHover();
    }

    private void PositionOverlay()
    {
        placementService.Place(this);
    }

    private void AnimateSurfaceTransition()
    {
        if (!contentRendered)
        {
            wasExpandedSurface = IsExpandedSurface(viewModel.Surface.Kind);
            return;
        }

        var isExpanded = IsExpandedSurface(viewModel.Surface.Kind);
        var durationKey = isExpanded
            ? IslandAnimationTokens.OpenDurationKey
            : IslandAnimationTokens.CloseDurationKey;
        var easingKey = isExpanded
            ? IslandAnimationTokens.OpenEaseKey
            : IslandAnimationTokens.CloseEaseKey;
        var duration = IslandAnimationTokens.Duration(this, durationKey, TimeSpan.FromMilliseconds(240));
        var easing = IslandAnimationTokens.Easing(this, easingKey);

        if (isExpanded)
        {
            AnimateExpandedContentIn(duration, easing);
            AnimateIslandScale(0.965, 1.0, duration, easing);
        }
        else if (wasExpandedSurface)
        {
            AnimateIslandScale(0.985, 1.0, duration, easing);
        }

        wasExpandedSurface = isExpanded;
    }

    private void AnimateExpandedContentIn(TimeSpan duration, IEasingFunction? easing)
    {
        var blurRadius = IslandAnimationTokens.Double(this, IslandAnimationTokens.BlurFadeRadiusKey, 5);
        AnimateElementBlurFade(ExpandedDivider, blurRadius, duration, easing);
        AnimateElementBlurFade(ExpandedBody, blurRadius, duration, easing);
    }

    private static void AnimateElementBlurFade(FrameworkElement element, double blurRadius, TimeSpan duration, IEasingFunction? easing)
    {
        var blur = element.Effect as BlurEffect;
        if (blur is null)
        {
            blur = new BlurEffect();
            element.Effect = blur;
        }

        element.Opacity = 0;
        blur.Radius = blurRadius;
        IslandAnimationTokens.AnimateDouble(element, OpacityProperty, 0, 1, duration, easing);
        IslandAnimationTokens.AnimateDouble(blur, BlurEffect.RadiusProperty, blurRadius, 0, duration, easing);
    }

    private void AnimateIslandScale(double from, double to, TimeSpan duration, IEasingFunction? easing)
    {
        IslandChromeScale.ScaleY = from;
        IslandAnimationTokens.AnimateDouble(IslandChromeScale, System.Windows.Media.ScaleTransform.ScaleYProperty, from, to, duration, easing);
    }

    private static bool IsExpandedSurface(IslandSurfaceKind surfaceKind)
    {
        return surfaceKind is IslandSurfaceKind.SessionList
            or IslandSurfaceKind.ApprovalCard
            or IslandSurfaceKind.QuestionCard
            or IslandSurfaceKind.CompletionCard;
    }
}
