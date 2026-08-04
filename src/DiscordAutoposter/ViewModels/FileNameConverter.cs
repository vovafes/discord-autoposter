using System;
using System.Globalization;
using System.IO;
using Avalonia.Data.Converters;

namespace DiscordAutoposter.ViewModels
{
    public class FileNameConverter : IValueConverter
    {
        public static readonly FileNameConverter Instance = new FileNameConverter();

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return value is string path ? Path.GetFileName(path) : value;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}
