using MonitoringSystem.Models;
using System.Globalization;

namespace MonitoringSystem.Converters;

public class AlarmLevelToColorConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value switch
        {
            AlarmLevel.Alarm => Colors.Red,
            AlarmLevel.Warning => Colors.Orange,
            _ => Colors.Green
        };
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}

