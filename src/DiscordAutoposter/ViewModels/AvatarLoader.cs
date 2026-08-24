using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;
using Avalonia.Media.Imaging;

namespace DiscordAutoposter.ViewModels
{
    // Small shared cache so every account picker / preview can show the
    // Discord avatar without re-downloading it each time it's selected.
    public static class AvatarLoader
    {
        private static readonly HttpClient Http = new HttpClient();
        private static readonly Dictionary<string, Bitmap> Cache = new Dictionary<string, Bitmap>();

        public static async Task<Bitmap> LoadAsync(string userId, string avatarHash)
        {
            if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(avatarHash))
            {
                return null;
            }

            string key = userId + ":" + avatarHash;
            if (Cache.TryGetValue(key, out Bitmap cached))
            {
                return cached;
            }

            try
            {
                byte[] bytes = await Http.GetByteArrayAsync($"https://cdn.discordapp.com/avatars/{userId}/{avatarHash}.png?size=64");
                var bitmap = new Bitmap(new MemoryStream(bytes));
                Cache[key] = bitmap;
                return bitmap;
            }
            catch
            {
                return null;
            }
        }
    }
}
