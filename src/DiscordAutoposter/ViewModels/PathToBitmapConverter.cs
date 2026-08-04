using System;
using System.Globalization;
using System.IO;
using Avalonia.Data.Converters;
using Avalonia.Media.Imaging;

namespace DiscordAutoposter.ViewModels
{
    // Loads a local image file path into a Bitmap for the message preview.
    // Non-image files (or missing files) just render as no image.
    public class PathToBitmapConverter : IValueConverter
    {
        public static readonly PathToBitmapConverter Instance = new PathToBitmapConverter();

        private static readonly string[] ImageExtensions = { ".png", ".jpg", ".jpeg", ".gif", ".webp", ".bmp" };

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is not string path || !File.Exists(path)) return null;
            if (Array.IndexOf(ImageExtensions, Path.GetExtension(path).ToLowerInvariant()) < 0) return null;
            try
            {
                return new Bitmap(path);
            }
            catch
            {
                return null;
            }
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}
