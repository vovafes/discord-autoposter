using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;

namespace DiscordAutoposter.Localization
{
    public class LanguageOption
    {
        public string Code { get; }
        public string DisplayName { get; }
        public LanguageOption(string code, string displayName) { Code = code; DisplayName = displayName; }
        public override string ToString() => DisplayName;
    }

    // Runtime UI localization for Avalonia, mirroring the WPF app's
    // App.Language mechanism: swap a merged ResourceDictionary so every
    // {DynamicResource key} binding in the views updates immediately.
    public static class LocalizationManager
    {
        public const string ResourceMarker = "__loc_dictionary__";

        public static readonly LanguageOption[] Languages =
        {
            new LanguageOption("en-US", "English"),
            new LanguageOption("ru-RU", "Русский"),
            new LanguageOption("uk-UA", "Українська"),
            new LanguageOption("pl-PL", "Polski"),
            new LanguageOption("de-DE", "Deutsch"),
        };

        public static string CurrentLanguage { get; private set; } = "en-US";

        public static event EventHandler LanguageChanged;

        public static void SetLanguage(string code)
        {
            if (!Strings.All.ContainsKey(code))
            {
                code = "en-US";
            }
            CurrentLanguage = code;

            var dictionary = new ResourceDictionary();
            foreach (KeyValuePair<string, string> entry in Strings.All[code])
            {
                dictionary[entry.Key] = entry.Value;
            }

            IResourceDictionary appResources = Application.Current!.Resources;
            ResourceDictionary existing = appResources.MergedDictionaries
                .OfType<ResourceDictionary>()
                .FirstOrDefault(d => d.ContainsKey(ResourceMarker));

            dictionary[ResourceMarker] = code;

            if (existing != null)
            {
                int index = appResources.MergedDictionaries.IndexOf(existing);
                appResources.MergedDictionaries[index] = dictionary;
            }
            else
            {
                appResources.MergedDictionaries.Add(dictionary);
            }

            LanguageChanged?.Invoke(null, EventArgs.Empty);
        }

        // Used from C# (view models, services) where a DynamicResource binding isn't available.
        public static string Get(string key)
        {
            if (Strings.All.TryGetValue(CurrentLanguage, out var dict) && dict.TryGetValue(key, out string value))
            {
                return value;
            }
            return Strings.All["en-US"].TryGetValue(key, out string fallback) ? fallback : key;
        }
    }
}
