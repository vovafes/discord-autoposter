using System;
using System.Globalization;
using Avalonia.Data.Converters;

namespace DiscordAutoposter.ViewModels
{
    public class BoolToAdvancedLabelConverter : IValueConverter
    {
        public static readonly BoolToAdvancedLabelConverter Instance = new BoolToAdvancedLabelConverter();

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return value is true ? "▲ Hide advanced options (delays, limits, schedule)" : "▼ Advanced options (delays, limits, schedule)";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}
