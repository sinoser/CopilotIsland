using System.Windows;
using System.Windows.Media.Animation;

namespace CopilotIsland.App.Tests;

public sealed class IslandAnimationResourceTests
{
    [Fact]
    public void IslandAnimations_DefinesExpectedMotionTokens()
    {
        var resources = LoadAnimationResources();

        Assert.Equal(420d, Assert.IsType<double>(resources["IslandAnimationOpenMilliseconds"]));
        Assert.Equal(380d, Assert.IsType<double>(resources["IslandAnimationCloseMilliseconds"]));
        Assert.Equal(300d, Assert.IsType<double>(resources["IslandAnimationPopMilliseconds"]));
        Assert.Equal(120d, Assert.IsType<double>(resources["IslandAnimationMicroMilliseconds"]));
        Assert.Equal(5d, Assert.IsType<double>(resources["IslandAnimationBlurFadeRadius"]));
        Assert.Equal(4d, Assert.IsType<double>(resources["IslandAnimationMorphBlurRadius"]));
        Assert.IsType<BackEase>(resources["IslandAnimationOpenEase"]);
        Assert.IsType<QuadraticEase>(resources["IslandAnimationCloseEase"]);
        Assert.IsType<BackEase>(resources["IslandAnimationPopEase"]);
        Assert.IsType<CubicEase>(resources["IslandAnimationMicroEase"]);
    }

    private static ResourceDictionary LoadAnimationResources()
    {
        return new ResourceDictionary
        {
            Source = new Uri(
                "pack://application:,,,/CopilotIsland.App;component/Resources/Styles/IslandAnimations.xaml",
                UriKind.Absolute),
        };
    }
}
