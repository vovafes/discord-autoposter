using System.Collections.Generic;

namespace DiscordAutoposter.Discord
{
    // Minimal placeholder for the localization system carried over from the
    // WPF app (Resources/lang*.xaml). Full multi-language resource loading
    // is not ported yet - this just keeps DiscordControl's error messages
    // human-readable while the rest of the app is being migrated.
    public static class Strings
    {
        private static readonly Dictionary<string, string> Values = new Dictionary<string, string>
        {
            ["error"] = "Error",
            ["error400"] = "Error 400. Error in the message text.",
            ["error401"] = "Error 401. Invalid token or your Discord token has expired.",
            ["error403"] = "Error 403. Discord banned. You may be prohibited from sending messages to this channel or attaching files.",
            ["error404"] = "Error 404. Channel not found.",
            ["error429"] = "Error 429. Please wait a little longer (the channel is set to slow mode).",
            ["error500"] = "Error 500. Check your internet connection.",
            ["error499"] = "Error. Failed to send files.",
            ["error_loading"] = "(loading error)",
            ["error_loading_account"] = "Error loading account",
            ["check_internet_or_token"] = "Check the internet connection or token.",
            ["prev_message_deleted"] = "The previous message was successfully deleted.",
            ["message_send"] = "Message sent successfully",
            ["text_to_support"] = "Contact support.",
            ["without_category"] = "Without category",
            ["failed_send_files"] = "An error occurred while sending files",
        };

        public static string Get(string key)
        {
            return Values.TryGetValue(key, out string value) ? value : key;
        }
    }
}
