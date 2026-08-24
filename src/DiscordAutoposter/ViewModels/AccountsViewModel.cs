using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DiscordAutoposter.Data;
using DiscordAutoposter.Discord;
using DiscordAutoposter.Localization;
using DiscordAutoposter.Services;

namespace DiscordAutoposter.ViewModels
{
    public partial class AccountItemViewModel : ViewModelBase
    {
        public AccountRecord Record { get; }

        public int Id => Record.Id;
        public string Name => string.IsNullOrEmpty(Record.Name) ? "(loading...)" : Record.Name;
        public string Token => Record.Token;

        [ObservableProperty]
        private Bitmap avatar;

        public AccountItemViewModel(AccountRecord record)
        {
            Record = record;
        }

        public void Refresh()
        {
            OnPropertyChanged(nameof(Name));
        }

        public async Task LoadAvatarAsync(string userId, string avatarHash)
        {
            Avatar = await AvatarLoader.LoadAsync(userId, avatarHash);
        }
    }

    public partial class AccountsViewModel : ViewModelBase
    {
        private readonly AppDatabase db;
        private readonly AccountsService accountsService;

        public ObservableCollection<AccountItemViewModel> Accounts { get; } = new ObservableCollection<AccountItemViewModel>();

        [ObservableProperty]
        private string newToken = "";

        [ObservableProperty]
        private string statusMessage = "";

        [ObservableProperty]
        private bool isBusy;

        public AccountsViewModel(AppDatabase db, AccountsService accountsService)
        {
            this.db = db;
            this.accountsService = accountsService;
        }

        [RelayCommand]
        private void OpenBrowserLogin()
        {
            try
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("https://discord.com/app") { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                StatusMessage = ex.Message;
            }
        }

        public async Task LoadAsync()
        {
            IsBusy = true;
            StatusMessage = LocalizationManager.Get("accounts_loading");
            Accounts.Clear();
            var records = await accountsService.LoadAllAsync();
            foreach (var record in records)
            {
                var item = new AccountItemViewModel(record);
                Accounts.Add(item);
                DiscordControl control = accountsService.Get(record.Id);
                if (control != null) _ = item.LoadAvatarAsync(control.userID, control.avatar);
            }
            StatusMessage = Accounts.Count == 0 ? LocalizationManager.Get("accounts_none_yet") : "";
            IsBusy = false;
        }

        [RelayCommand]
        private async Task AddAccount()
        {
            if (string.IsNullOrWhiteSpace(NewToken))
            {
                return;
            }
            IsBusy = true;
            StatusMessage = LocalizationManager.Get("accounts_checking_token");
            try
            {
                AccountRecord record = await accountsService.AddAsync(NewToken.Trim());
                AccountItemViewModel existing = Accounts.FirstOrDefault(a => a.Id == record.Id);
                if (existing == null)
                {
                    existing = new AccountItemViewModel(record);
                    Accounts.Add(existing);
                }
                else
                {
                    existing.Refresh();
                }
                DiscordControl control = accountsService.Get(record.Id);
                if (control != null) _ = existing.LoadAvatarAsync(control.userID, control.avatar);
                NewToken = "";
                StatusMessage = string.Format(LocalizationManager.Get("accounts_added"), record.Name);
            }
            catch (Exception ex)
            {
                StatusMessage = ex.Message;
            }
            finally
            {
                IsBusy = false;
            }
        }

        [RelayCommand]
        private void RemoveAccount(AccountItemViewModel item)
        {
            if (item == null) return;
            accountsService.Remove(item.Id);
            Accounts.Remove(item);
        }
    }
}
