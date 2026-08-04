using System.Collections.Generic;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using DiscordAutoposter.Data;
using DiscordAutoposter.Localization;

namespace DiscordAutoposter.ViewModels
{
    public partial class SettingsViewModel : ViewModelBase
    {
        private readonly AppDatabase db;
        private bool loading;

        [ObservableProperty]
        private bool desktopNotifyMessages;

        [ObservableProperty]
        private bool desktopNotifySearch;

        [ObservableProperty]
        private bool showFullSearchText;

        [ObservableProperty]
        private LanguageOption selectedLanguage;

        public IReadOnlyList<LanguageOption> Languages => LocalizationManager.Languages;

        public string DataFolder => AppDatabase.DataFolder;

        public SettingsViewModel(AppDatabase db)
        {
            this.db = db;
            loading = true;
            AppSettings settings = db.GetSettings();
            DesktopNotifyMessages = settings.DesktopNotifyMessages;
            DesktopNotifySearch = settings.DesktopNotifySearch;
            ShowFullSearchText = settings.ShowFullSearchText;
            SelectedLanguage = LocalizationManager.Languages.FirstOrDefault(l => l.Code == settings.Language)
                ?? LocalizationManager.Languages[0];
            loading = false;
        }

        partial void OnDesktopNotifyMessagesChanged(bool value) => Save();
        partial void OnDesktopNotifySearchChanged(bool value) => Save();
        partial void OnShowFullSearchTextChanged(bool value) => Save();

        partial void OnSelectedLanguageChanged(LanguageOption value)
        {
            if (value == null) return;
            LocalizationManager.SetLanguage(value.Code);
            Save();
        }

        private void Save()
        {
            if (loading) return;
            db.SaveSettings(new AppSettings
            {
                DesktopNotifyMessages = DesktopNotifyMessages,
                DesktopNotifySearch = DesktopNotifySearch,
                ShowFullSearchText = ShowFullSearchText,
                Language = SelectedLanguage?.Code ?? "en-US",
            });
        }
    }
}
