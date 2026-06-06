using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace CopilotIsland.App.Tests;

public sealed class ThemeResourceTests
{
    [Fact]
    public void Tokens_DefineTypographyAndRadius()
    {
        var resources = Load("Resources/Themes/Tokens.xaml");

        Assert.Equal(14d, Assert.IsType<double>(resources["FontSizeBase"]));
        Assert.Equal(12d, Assert.IsType<double>(resources["FontSizeSm"]));
        Assert.IsType<CornerRadius>(resources["CornerRadiusMd"]);
        Assert.IsType<FontFamily>(resources["AppFontFamily"]);
    }

    [Fact]
    public void LightTheme_DefinesExpectedColors()
    {
        var resources = Load("Resources/Themes/Light.xaml");

        Assert.Equal(Color.FromArgb(0xFF, 0xF2, 0xF2, 0xF7), BrushColor(resources, "BgPrimaryBrush"));
        Assert.Equal(Color.FromArgb(0xFF, 0x00, 0x7A, 0xFF), BrushColor(resources, "AccentBrush"));
        Assert.Equal(Color.FromArgb(0xFF, 0x1C, 0x1C, 0x1E), BrushColor(resources, "TextPrimaryBrush"));
    }

    [Fact]
    public void DarkTheme_DefinesExpectedColors()
    {
        var resources = Load("Resources/Themes/Dark.xaml");

        Assert.Equal(Color.FromArgb(0xFF, 0x00, 0x00, 0x00), BrushColor(resources, "BgPrimaryBrush"));
        Assert.Equal(Color.FromArgb(0xFF, 0x00, 0x7A, 0xFF), BrushColor(resources, "AccentBrush"));
        Assert.Equal(Color.FromArgb(0xFF, 0xFF, 0xFF, 0xFF), BrushColor(resources, "TextPrimaryBrush"));
    }

    [Fact]
    public void LightAndDark_DefineIdenticalKeySets()
    {
        var light = KeyNames(Load("Resources/Themes/Light.xaml"));
        var dark = KeyNames(Load("Resources/Themes/Dark.xaml"));

        Assert.Equal(light, dark);
    }

    private static Color BrushColor(ResourceDictionary resources, string key) =>
        Assert.IsType<SolidColorBrush>(resources[key]).Color;

    private static IEnumerable<string> KeyNames(ResourceDictionary resources) =>
        resources.Keys.Cast<object>().Select(key => key.ToString()!).OrderBy(name => name, StringComparer.Ordinal);

    private static ResourceDictionary Load(string componentPath) =>
        new()
        {
            Source = new Uri(
                $"pack://application:,,,/CopilotIsland.App;component/{componentPath}",
                UriKind.Absolute),
        };
}
