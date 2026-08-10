using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DiscordAutoposter.Data;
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

        public AccountItemViewModel(AccountRecord record)
        {
            Record = record;
        }

        public void Refresh()
        {
            OnPropertyChanged(nameof(Name));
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

        public async Task LoadAsync()
        {
            IsBusy = true;
            StatusMessage = LocalizationManager.Get("accounts_loading");
            Accounts.Clear();
            var records = await accountsService.LoadAllAsync();
            foreach (var record in records)
            {
                Accounts.Add(new AccountItemViewModel(record));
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
                if (existing != null) existing.Refresh();
                else Accounts.Add(new AccountItemViewModel(record));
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
