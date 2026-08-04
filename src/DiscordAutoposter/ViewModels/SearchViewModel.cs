using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DiscordAutoposter.Data;
using DiscordAutoposter.Discord;
using DiscordAutoposter.Localization;
using DiscordAutoposter.Services;

namespace DiscordAutoposter.ViewModels
{
    public partial class SearchJobItemViewModel : ViewModelBase
    {
        public SearchJobRecord Record { get; }

        public string Name => Record.Name;
        public string Destination => $"{Record.ServerName} / #{Record.ChannelName}";

        [ObservableProperty]
        private bool isRunning;

        public ObservableCollection<string> Matches { get; } = new ObservableCollection<string>();

        public SearchJobItemViewModel(SearchJobRecord record)
        {
            Record = record;
        }
    }

    public partial class SearchViewModel : ViewModelBase
    {
        private readonly AppDatabase db;
        private readonly AccountsService accountsService;
        private readonly JobRunnerService jobs;

        public ObservableCollection<AccountItemViewModel> Accounts { get; }
        public ObservableCollection<SearchJobItemViewModel> Jobs { get; } = new ObservableCollection<SearchJobItemViewModel>();
        public ObservableCollection<Server> Servers { get; } = new ObservableCollection<Server>();
        public ObservableCollection<ChannelOption> Channels { get; } = new ObservableCollection<ChannelOption>();

        [ObservableProperty]
        private AccountItemViewModel selectedAccount;

        [ObservableProperty]
        private Server selectedServer;

        [ObservableProperty]
        private ChannelOption selectedChannel;

        [ObservableProperty]
        private string newJobName = "";

        [ObservableProperty]
        private string newJobKeywords = "";

        [ObservableProperty]
        private string newJobIgnoreList = "";

        [ObservableProperty]
        private string statusMessage = "";

        public SearchViewModel(AppDatabase db, AccountsService accountsService, JobRunnerService jobs, ObservableCollection<AccountItemViewModel> accounts)
        {
            this.db = db;
            this.accountsService = accountsService;
            this.jobs = jobs;
            Accounts = accounts;

            jobs.LogAdded += (_, e) =>
            {
                if (!e.IsSearchJob) return;
                SearchJobItemViewModel job = Jobs.FirstOrDefault(j => j.Record.Id == e.JobId);
                if (job != null)
                {
                    job.Matches.Insert(0, e.Text);
                    while (job.Matches.Count > 200) job.Matches.RemoveAt(job.Matches.Count - 1);
                }
            };
            jobs.StateChanged += (_, e) =>
            {
                if (!e.IsSearchJob) return;
                SearchJobItemViewModel job = Jobs.FirstOrDefault(j => j.Record.Id == e.JobId);
                if (job != null) job.IsRunning = e.IsRunning;
            };
        }

        public void LoadJobs()
        {
            Jobs.Clear();
            foreach (SearchJobRecord record in db.GetSearchJobs())
            {
                Jobs.Add(new SearchJobItemViewModel(record));
            }
        }

        async partial void OnSelectedAccountChanged(AccountItemViewModel value)
        {
            Servers.Clear();
            Channels.Clear();
            if (value == null) return;

            StatusMessage = LocalizationManager.Get("status_loading_servers");
            await accountsService.EnsureServersLoadedAsync(value.Id);
            DiscordControl control = accountsService.Get(value.Id);
            if (control != null)
            {
                foreach (Server server in control.Servers) Servers.Add(server);
            }
            StatusMessage = Servers.Count == 0 ? LocalizationManager.Get("status_no_servers") : "";
        }

        async partial void OnSelectedServerChanged(Server value)
        {
            Channels.Clear();
            if (value == null || SelectedAccount == null) return;

            int index = Servers.IndexOf(value);
            StatusMessage = LocalizationManager.Get("status_loading_channels");
            await accountsService.EnsureChannelsLoadedAsync(SelectedAccount.Id, index);
            foreach (Category category in value.Categories)
            {
                foreach (Channel channel in category.Channels)
                {
                    Channels.Add(new ChannelOption
                    {
                        ServerId = value.ID,
                        ServerName = value.Name,
                        ChannelId = channel.ID,
                        ChannelName = channel.Name,
                        CategoryName = category.Name,
                    });
                }
            }
            StatusMessage = "";
        }

        [RelayCommand]
        private void CreateJob()
        {
            if (SelectedAccount == null || SelectedChannel == null)
            {
                StatusMessage = LocalizationManager.Get("search_status_pick_first");
                return;
            }

            var record = new SearchJobRecord
            {
                Name = string.IsNullOrWhiteSpace(NewJobName) ? $"#{SelectedChannel.ChannelName}" : NewJobName,
                AccountId = SelectedAccount.Id,
                ServerId = SelectedChannel.ServerId,
                ServerName = SelectedChannel.ServerName,
                ChannelId = SelectedChannel.ChannelId,
                ChannelName = SelectedChannel.ChannelName,
                Keywords = NewJobKeywords,
                IgnoreList = NewJobIgnoreList,
            };
            db.SaveSearchJob(record);
            Jobs.Add(new SearchJobItemViewModel(record));

            NewJobName = "";
            NewJobKeywords = "";
            NewJobIgnoreList = "";
            StatusMessage = LocalizationManager.Get("search_status_created");
        }

        [RelayCommand]
        private void ToggleJob(SearchJobItemViewModel job)
        {
            if (job == null) return;
            if (job.IsRunning) jobs.StopSearchJob(job.Record.Id);
            else jobs.StartSearchJob(job.Record);
        }

        [RelayCommand]
        private void DeleteJob(SearchJobItemViewModel job)
        {
            if (job == null) return;
            jobs.StopSearchJob(job.Record.Id);
            db.DeleteSearchJob(job.Record.Id);
            Jobs.Remove(job);
        }
    }
}
