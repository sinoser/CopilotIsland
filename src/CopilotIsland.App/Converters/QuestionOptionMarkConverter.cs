using System.Globalization;
using System.Windows.Data;

namespace CopilotIsland.App.Converters;

public sealed class QuestionOptionMarkConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value is true ? "x" : " ";
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return Binding.DoNothing;
    }
}
