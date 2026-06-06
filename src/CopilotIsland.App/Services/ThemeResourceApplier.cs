using System.Windows;
using CopilotIsland.App.Services.Interfaces;

namespace CopilotIsland.App.Services;

/// <summary>
/// Applies a theme by swapping the Light/Dark <see cref="ResourceDictionary"/> merged into the
/// running <see cref="Application"/>. Consumers reference the semantic brushes via DynamicResource,
/// so they update live when the dictionary is swapped.
/// </summary>
public sealed class ThemeResourceApplier : IThemeResourceApplier
{
    private static readonly Uri LightThemeUri = new(
        "pack://application:,,,/CopilotIsland.App;component/Resources/Themes/Light.xaml",
        UriKind.Absolute);

    private static readonly Uri DarkThemeUri = new(
        "pack://application:,,,/CopilotIsland.App;component/Resources/Themes/Dark.xaml",
        UriKind.Absolute);

    public void Apply(AppTheme theme)
    {
        var application = Application.Current;
        if (application is null)
        {
            return;
        }

        var targetUri = theme == AppTheme.Dark ? DarkThemeUri : LightThemeUri;
        var dictionaries = application.Resources.MergedDictionaries;

        for (var index = dictionaries.Count - 1; index >= 0; index--)
        {
            var source = dictionaries[index].Source;
            if (source == LightThemeUri || source == DarkThemeUri)
            {
                dictionaries.RemoveAt(index);
            }
        }

        dictionaries.Add(new ResourceDictionary { Source = targetUri });
    }
}
