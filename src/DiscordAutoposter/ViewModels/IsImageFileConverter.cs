using System;
using System.Globalization;
using System.IO;
using Avalonia.Data.Converters;

namespace DiscordAutoposter.ViewModels
{
    public class IsImageFileConverter : IValueConverter
    {
        public static readonly IsImageFileConverter Instance = new IsImageFileConverter();

        private static readonly string[] ImageExtensions = { ".png", ".jpg", ".jpeg", ".gif", ".webp", ".bmp" };

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is not string path) return false;
            return Array.IndexOf(ImageExtensions, Path.GetExtension(path).ToLowerInvariant()) >= 0;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}
