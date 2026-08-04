using CommunityToolkit.Mvvm.ComponentModel;
using DiscordAutoposter.Data;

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

        public string DataFolder => AppDatabase.DataFolder;

        public SettingsViewModel(AppDatabase db)
        {
            this.db = db;
            loading = true;
            AppSettings settings = db.GetSettings();
            DesktopNotifyMessages = settings.DesktopNotifyMessages;
            DesktopNotifySearch = settings.DesktopNotifySearch;
            ShowFullSearchText = settings.ShowFullSearchText;
            loading = false;
        }

        partial void OnDesktopNotifyMessagesChanged(bool value) => Save();
        partial void OnDesktopNotifySearchChanged(bool value) => Save();
        partial void OnShowFullSearchTextChanged(bool value) => Save();

        private void Save()
        {
            if (loading) return;
            db.SaveSettings(new AppSettings
            {
                DesktopNotifyMessages = DesktopNotifyMessages,
                DesktopNotifySearch = DesktopNotifySearch,
                ShowFullSearchText = ShowFullSearchText,
            });
        }
    }
}
