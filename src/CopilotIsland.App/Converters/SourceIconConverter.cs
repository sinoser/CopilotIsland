using System.Globalization;
using System.Windows.Data;

namespace CopilotIsland.App.Converters;

public sealed partial class SourceIconConverter : IValueConverter
{
    private static readonly IReadOnlyDictionary<string, string> IconNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["claude"] = "claude",
        ["codex"] = "codex",
        ["gemini"] = "gemini",
        ["cursor"] = "cursor",
        ["cursor-cli"] = "cursor",
        ["trae"] = "trae",
        ["traecn"] = "trae",
        ["traecli"] = "trae",
        ["copilot"] = "copilot",
        ["qoder"] = "qoder",
        ["qoder-cli"] = "qoder",
        ["droid"] = "factory",
        ["codebuddy"] = "codebuddy",
        ["codybuddycn"] = "codebuddy",
        ["stepfun"] = "stepfun",
        ["opencode"] = "opencode",
        ["antigravity"] = "antigravity",
        ["workbuddy"] = "workbuddy",
        ["hermes"] = "hermes",
        ["qwen"] = "qwen",
        ["kimi"] = "kimi",
        ["pi"] = "pi",
        ["cline"] = "cline",
    };

    public object? Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not string source || !IconNames.TryGetValue(source, out var iconName))
        {
            return null;
        }

        return new Uri($"pack://application:,,,/Resources/cli-icons/{iconName}.png", UriKind.Absolute);
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}

public sealed class SourceIconFallbackVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value is string source && SourceIconConverter.HasIcon(source)
            ? System.Windows.Visibility.Collapsed
            : System.Windows.Visibility.Visible;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}

public sealed partial class SourceIconConverter
{
    public static bool HasIcon(string source)
    {
        return IconNames.ContainsKey(source);
    }
}

public sealed class SourceIconVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value is string source && SourceIconConverter.HasIcon(source)
            ? System.Windows.Visibility.Visible
            : System.Windows.Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
