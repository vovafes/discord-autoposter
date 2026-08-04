using System.Reflection;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DiscordAutoposter.Data;
using DiscordAutoposter.Services;

namespace DiscordAutoposter.ViewModels
{
    public partial class MainWindowViewModel : ViewModelBase
    {
        private readonly AppDatabase db;
        private readonly AccountsService accountsService;
        private readonly JobRunnerService jobRunner;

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
        private void ShowAccounts() { CurrentPage = Accounts; CurrentPageName = "Accounts"; }

        [RelayCommand]
        private void ShowMessages() { CurrentPage = Messages; CurrentPageName = "Autoposter"; }

        [RelayCommand]
        private void ShowSearch() { CurrentPage = Search; CurrentPageName = "Search"; }

        [RelayCommand]
        private void ShowLogs() { CurrentPage = Logs; CurrentPageName = "Logs"; }

        [RelayCommand]
        private void ShowSettings() { CurrentPage = Settings; CurrentPageName = "Settings"; }

        public void Shutdown()
        {
            jobRunner.StopAll();
        }
    }
}
