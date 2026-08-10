using System.Reflection;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DiscordAutoposter.Data;
using DiscordAutoposter.Localization;
using DiscordAutoposter.Services;

namespace DiscordAutoposter.ViewModels
{
    public partial class MainWindowViewModel : ViewModelBase
    {
        private readonly AppDatabase db;
        private readonly AccountsService accountsService;
        private readonly JobRunnerService jobRunner;
        private string currentPageKey = "nav_accounts";

        public AccountsViewModel Accounts { get; }
        public MessagesViewModel Messages { get; }
        public SearchViewModel Search { get; }
        public LogsViewModel Logs { get; }
        public SettingsViewModel Settings { get; }

        public string VersionText => "v" + (Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "1.0.0");

        [ObservableProperty]
        private ViewModelBase currentPage;

        [ObservableProperty]
        private string currentPageName = "Accounts";

        [ObservableProperty]
        private bool isAccountsPage = true;

        [ObservableProperty]
        private bool isMessagesPage;

        [ObservableProperty]
        private bool isSearchPage;

        [ObservableProperty]
        private bool isLogsPage;

        [ObservableProperty]
        private bool isSettingsPage;

        public MainWindowViewModel()
        {
            db = new AppDatabase();
            accountsService = new AccountsService(db);
            jobRunner = new JobRunnerService(db, accountsService);

            Accounts = new AccountsViewModel(db, accountsService);
            Messages = new MessagesViewModel(db, accountsService, jobRunner, Accounts.Accounts);
            Search = new SearchViewModel(db, accountsService, jobRunner, Accounts.Accounts);
            Logs = new LogsViewModel(jobRunner);
            Settings = new SettingsViewModel(db);

            CurrentPage = Accounts;
            RefreshPageName();
            LocalizationManager.LanguageChanged += (_, _) => RefreshPageName();
        }

        private void RefreshPageName()
        {
            CurrentPageName = LocalizationManager.Get(currentPageKey);
        }

        public async Task InitializeAsync()
        {
            await Accounts.LoadAsync();
            Messages.LoadJobs();
            Search.LoadJobs();

            foreach (MessageJobItemViewModel job in Messages.Jobs)
            {
                if (job.Record.AutoStart) jobRunner.StartMessageJob(job.Record);
            }
            foreach (SearchJobItemViewModel job in Search.Jobs)
            {
                if (job.Record.AutoStart) jobRunner.StartSearchJob(job.Record);
            }
        }

        [RelayCommand]
        private void ShowAccounts() { CurrentPage = Accounts; currentPageKey = "nav_accounts"; RefreshPageName(); SetActivePage(isAccounts: true); }

        [RelayCommand]
        private void ShowMessages() { CurrentPage = Messages; currentPageKey = "nav_autoposter"; RefreshPageName(); SetActivePage(isMessages: true); }

        [RelayCommand]
        private void ShowSearch() { CurrentPage = Search; currentPageKey = "nav_search"; RefreshPageName(); SetActivePage(isSearch: true); }

        [RelayCommand]
        private void ShowLogs() { CurrentPage = Logs; currentPageKey = "nav_logs"; RefreshPageName(); SetActivePage(isLogs: true); }

        [RelayCommand]
        private void ShowSettings() { CurrentPage = Settings; currentPageKey = "nav_settings"; RefreshPageName(); SetActivePage(isSettings: true); }

        private void SetActivePage(bool isAccounts = false, bool isMessages = false, bool isSearch = false, bool isLogs = false, bool isSettings = false)
        {
            IsAccountsPage = isAccounts;
            IsMessagesPage = isMessages;
            IsSearchPage = isSearch;
            IsLogsPage = isLogs;
            IsSettingsPage = isSettings;
        }

        public void Shutdown()
        {
            jobRunner.StopAll();
        }
    }
}
