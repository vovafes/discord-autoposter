using System;
using System.Globalization;
using Avalonia.Data.Converters;
using DiscordAutoposter.Localization;

namespace DiscordAutoposter.ViewModels
{
    public class BoolToAdvancedLabelConverter : IValueConverter
    {
        public static readonly BoolToAdvancedLabelConverter Instance = new BoolToAdvancedLabelConverter();

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return value is true ? LocalizationManager.Get("messages_advanced_hide") : LocalizationManager.Get("messages_advanced_show");
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}
