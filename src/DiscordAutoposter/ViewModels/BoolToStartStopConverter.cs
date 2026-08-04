using System;
using System.Globalization;
using Avalonia.Data.Converters;
using DiscordAutoposter.Localization;

namespace DiscordAutoposter.ViewModels
{
    public class BoolToStartStopConverter : IValueConverter
    {
        public static readonly BoolToStartStopConverter Instance = new BoolToStartStopConverter();

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return value is true ? LocalizationManager.Get("job_stop") : LocalizationManager.Get("job_start");
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}
