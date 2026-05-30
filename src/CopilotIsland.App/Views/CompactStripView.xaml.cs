using System.ComponentModel;
using System.Windows.Controls;
using System.Windows.Media.Effects;
using System.Windows.Threading;
using CopilotIsland.App.ViewModels;

namespace CopilotIsland.App.Views;

public partial class CompactStripView : UserControl
{
    private INotifyPropertyChanged? observedViewModel;

    public CompactStripView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        Unloaded += OnUnloaded;
    }

    private void OnDataContextChanged(object sender, System.Windows.DependencyPropertyChangedEventArgs e)
    {
        DetachViewModel();

        if (e.NewValue is INotifyPropertyChanged next)
        {
            observedViewModel = next;
            observedViewModel.PropertyChanged += OnViewModelPropertyChanged;
        }
    }

    private void OnUnloaded(object sender, System.Windows.RoutedEventArgs e)
    {
        DetachViewModel();
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(OverlayViewModel.CompactTitle))
        {
            Dispatcher.BeginInvoke(() => AnimateMorph(CompactTitleText), DispatcherPriority.Render);
        }

        if (e.PropertyName is nameof(OverlayViewModel.CompactDetail))
        {
            Dispatcher.BeginInvoke(() => AnimateMorph(CompactDetailText), DispatcherPriority.Render);
        }
    }

    private void AnimateMorph(TextBlock textBlock)
    {
        if (!IsLoaded)
        {
            return;
        }

        var duration = IslandAnimationTokens.Duration(
            this,
            IslandAnimationTokens.MicroDurationKey,
            TimeSpan.FromMilliseconds(120));
        var easing = IslandAnimationTokens.Easing(this, IslandAnimationTokens.MicroEaseKey);
        var blurRadius = IslandAnimationTokens.Double(this, IslandAnimationTokens.MorphBlurRadiusKey, 4);
        var blur = textBlock.Effect as BlurEffect;
        if (blur is null)
        {
            blur = new BlurEffect();
            textBlock.Effect = blur;
        }

        textBlock.Opacity = 0.85;
        blur.Radius = blurRadius;
        IslandAnimationTokens.AnimateDouble(textBlock, OpacityProperty, 0.85, 1, duration, easing);
        IslandAnimationTokens.AnimateDouble(blur, BlurEffect.RadiusProperty, blurRadius, 0, duration, easing);
    }

    private void DetachViewModel()
    {
        if (observedViewModel is not null)
        {
            observedViewModel.PropertyChanged -= OnViewModelPropertyChanged;
            observedViewModel = null;
        }
    }
}
