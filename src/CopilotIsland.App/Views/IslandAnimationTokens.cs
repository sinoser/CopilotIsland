using System.Globalization;
using System.Windows;
using System.Windows.Media.Animation;

namespace CopilotIsland.App.Views;

internal static class IslandAnimationTokens
{
    public const string OpenDurationKey = "IslandAnimationOpenMilliseconds";
    public const string CloseDurationKey = "IslandAnimationCloseMilliseconds";
    public const string PopDurationKey = "IslandAnimationPopMilliseconds";
    public const string MicroDurationKey = "IslandAnimationMicroMilliseconds";
    public const string BlurFadeRadiusKey = "IslandAnimationBlurFadeRadius";
    public const string MorphBlurRadiusKey = "IslandAnimationMorphBlurRadius";
    public const string OpenEaseKey = "IslandAnimationOpenEase";
    public const string CloseEaseKey = "IslandAnimationCloseEase";
    public const string PopEaseKey = "IslandAnimationPopEase";
    public const string MicroEaseKey = "IslandAnimationMicroEase";

    public static TimeSpan Duration(FrameworkElement owner, string resourceKey, TimeSpan fallback)
    {
        return TimeSpan.FromMilliseconds(Double(owner, resourceKey, fallback.TotalMilliseconds));
    }

    public static double Double(FrameworkElement owner, string resourceKey, double fallback)
    {
        return owner.TryFindResource(resourceKey) switch
        {
            double value => value,
            int value => value,
            string value when double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed) => parsed,
            _ => fallback,
        };
    }

    public static IEasingFunction? Easing(FrameworkElement owner, string resourceKey)
    {
        return owner.TryFindResource(resourceKey) as IEasingFunction;
    }

    public static void AnimateDouble(
        IAnimatable target,
        DependencyProperty property,
        double? from,
        double to,
        TimeSpan duration,
        IEasingFunction? easing)
    {
        var animation = new DoubleAnimation
        {
            From = from,
            To = to,
            Duration = new Duration(duration),
            EasingFunction = easing,
            FillBehavior = FillBehavior.HoldEnd,
        };

        target.BeginAnimation(property, animation, HandoffBehavior.SnapshotAndReplace);
    }
}
