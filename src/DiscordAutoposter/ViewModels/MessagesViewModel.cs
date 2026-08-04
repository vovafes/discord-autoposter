using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DiscordAutoposter.Data;
using DiscordAutoposter.Discord;
using DiscordAutoposter.Services;

namespace DiscordAutoposter.ViewModels
{
    public partial class MessageJobItemViewModel : ViewModelBase
    {
        public MessageJobRecord Record { get; }

        public string Name => Record.Name;
        public string Destination => $"{Record.ServerName} / #{Record.ChannelName}";
        public int IntervalSeconds => Record.IntervalSeconds;
        public int AttachmentCount => Record.GetAttachmentPathsArray().Length;
        public bool HasAttachments => AttachmentCount > 0;

        [ObservableProperty]
        private bool isRunning;

        [ObservableProperty]
        private string lastLog = "";

        public MessageJobItemViewModel(MessageJobRecord record)
        {
            Record = record;
        }
    }

    public partial class MessagesViewModel : ViewModelBase
    {
        private readonly AppDatabase db;
        private readonly AccountsService accountsService;
        private readonly JobRunnerService jobs;

        public ObservableCollection<AccountItemViewModel> Accounts { get; }
        public ObservableCollection<MessageJobItemViewModel> Jobs { get; } = new ObservableCollection<MessageJobItemViewModel>();
        public ObservableCollection<Server> Servers { get; } = new ObservableCollection<Server>();
        public ObservableCollection<ChannelOption> Channels { get; } = new ObservableCollection<ChannelOption>();
        public ObservableCollection<string> NewJobAttachments { get; } = new ObservableCollection<string>();

        [ObservableProperty]
        private AccountItemViewModel selectedAccount;

        [ObservableProperty]
        private Server selectedServer;

        [ObservableProperty]
        private ChannelOption selectedChannel;

        [ObservableProperty]
        private string newJobName = "";

        [ObservableProperty]
        private string newJobContent = "";

        [ObservableProperty]
        private int newJobIntervalSeconds = 60;

        [ObservableProperty]
        private bool newJobIsRandomInterval;

        [ObservableProperty]
        private int newJobRandomIntervalFromSeconds = 60;

        [ObservableProperty]
        private int newJobRandomIntervalToSeconds = 120;

        [ObservableProperty]
        private bool newJobIsAntiSpam;

        [ObservableProperty]
        private int newJobAntiSpamCheckCount = 10;

        [ObservableProperty]
        private bool newJobIsLimited;

        [ObservableProperty]
        private int newJobLimitCount = 10;

        [ObservableProperty]
        private bool newJobIsAutoOff;

        [ObservableProperty]
        private System.DateTimeOffset? newJobAutoOffDate = System.DateTimeOffset.Now;

        [ObservableProperty]
        private System.TimeSpan? newJobAutoOffTime = System.TimeSpan.Zero;

        [ObservableProperty]
        private bool newJobIsDelayedStart;

        [ObservableProperty]
        private System.DateTimeOffset? newJobDelayedStartDate = System.DateTimeOffset.Now;

        [ObservableProperty]
        private System.TimeSpan? newJobDelayedStartTime = System.TimeSpan.Zero;

        [ObservableProperty]
        private bool newJobIsSchedule;

        [ObservableProperty]
        private System.TimeSpan? newJobScheduleStart = System.TimeSpan.Zero;

        [ObservableProperty]
        private System.TimeSpan? newJobScheduleStop = System.TimeSpan.Zero;

        [ObservableProperty]
        private bool newJobDeleteAfterNext;

        [ObservableProperty]
        private bool showAdvancedOptions;

        [ObservableProperty]
        private string statusMessage = "";

        public MessagesViewModel(AppDatabase db, AccountsService accountsService, JobRunnerService jobs, ObservableCollection<AccountItemViewModel> accounts)
        {
            this.db = db;
            this.accountsService = accountsService;
            this.jobs = jobs;
            Accounts = accounts;

            jobs.LogAdded += (_, e) =>
            {
                if (e.IsSearchJob) return;
                MessageJobItemViewModel job = Jobs.FirstOrDefault(j => j.Record.Id == e.JobId);
                if (job != null) job.LastLog = e.Text;
            };
            jobs.StateChanged += (_, e) =>
            {
                if (e.IsSearchJob) return;
                MessageJobItemViewModel job = Jobs.FirstOrDefault(j => j.Record.Id == e.JobId);
                if (job != null) job.IsRunning = e.IsRunning;
            };
        }

        public void LoadJobs()
        {
            Jobs.Clear();
            foreach (MessageJobRecord record in db.GetMessageJobs())
            {
                Jobs.Add(new MessageJobItemViewModel(record));
            }
        }

        async partial void OnSelectedAccountChanged(AccountItemViewModel value)
        {
            Servers.Clear();
            Channels.Clear();
            if (value == null) return;

            StatusMessage = "Loading servers...";
            await accountsService.EnsureServersLoadedAsync(value.Id);
            DiscordControl control = accountsService.Get(value.Id);
            if (control != null)
            {
                foreach (Server server in control.Servers) Servers.Add(server);
            }
            StatusMessage = Servers.Count == 0 ? "This account has no servers." : "";
        }

        async partial void OnSelectedServerChanged(Server value)
        {
            Channels.Clear();
            if (value == null || SelectedAccount == null) return;

            int index = Servers.IndexOf(value);
            StatusMessage = "Loading channels...";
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
            if (SelectedAccount == null || SelectedChannel == null || string.IsNullOrWhiteSpace(NewJobContent))
            {
                StatusMessage = "Pick an account, a channel and enter a message first.";
                return;
            }

            var record = new MessageJobRecord
            {
                Name = string.IsNullOrWhiteSpace(NewJobName) ? $"#{SelectedChannel.ChannelName}" : NewJobName,
                AccountId = SelectedAccount.Id,
                ServerId = SelectedChannel.ServerId,
                ServerName = SelectedChannel.ServerName,
                ChannelId = SelectedChannel.ChannelId,
                ChannelName = SelectedChannel.ChannelName,
                Content = NewJobContent,
                IntervalSeconds = NewJobIntervalSeconds <= 0 ? 60 : NewJobIntervalSeconds,
                AttachmentPaths = string.Join("|", NewJobAttachments),
                IsRandomInterval = NewJobIsRandomInterval,
                RandomIntervalFromSeconds = NewJobRandomIntervalFromSeconds,
                RandomIntervalToSeconds = NewJobRandomIntervalToSeconds,
                IsAntiSpam = NewJobIsAntiSpam,
                AntiSpamCheckCount = NewJobAntiSpamCheckCount,
                IsLimited = NewJobIsLimited,
                LimitCount = NewJobLimitCount,
                IsAutoOff = NewJobIsAutoOff,
                AutoOffAt = (NewJobAutoOffDate ?? System.DateTimeOffset.Now).Date + (NewJobAutoOffTime ?? System.TimeSpan.Zero),
                IsDelayedStart = NewJobIsDelayedStart,
                DelayedStartAt = (NewJobDelayedStartDate ?? System.DateTimeOffset.Now).Date + (NewJobDelayedStartTime ?? System.TimeSpan.Zero),
                IsSchedule = NewJobIsSchedule,
                ScheduleStart = NewJobScheduleStart ?? System.TimeSpan.Zero,
                ScheduleStop = NewJobScheduleStop ?? System.TimeSpan.Zero,
                DeleteAfterNext = NewJobDeleteAfterNext,
            };
            db.SaveMessageJob(record);
            Jobs.Add(new MessageJobItemViewModel(record));

            NewJobName = "";
            NewJobContent = "";
            NewJobAttachments.Clear();
            StatusMessage = "Job created.";
        }

        [RelayCommand]
        private void ToggleAdvancedOptions()
        {
            ShowAdvancedOptions = !ShowAdvancedOptions;
        }

        public void AddAttachmentPaths(IEnumerable<string> paths)
        {
            foreach (string path in paths)
            {
                if (!string.IsNullOrWhiteSpace(path) && !NewJobAttachments.Contains(path))
                {
                    NewJobAttachments.Add(path);
                }
            }
        }

        [RelayCommand]
        private void RemoveAttachment(string path)
        {
            NewJobAttachments.Remove(path);
        }

        [RelayCommand]
        private void ToggleJob(MessageJobItemViewModel job)
        {
            if (job == null) return;
            if (job.IsRunning) jobs.StopMessageJob(job.Record.Id);
            else jobs.StartMessageJob(job.Record);
        }

        [RelayCommand]
        private void DeleteJob(MessageJobItemViewModel job)
        {
            if (job == null) return;
            jobs.StopMessageJob(job.Record.Id);
            db.DeleteMessageJob(job.Record.Id);
            Jobs.Remove(job);
        }
    }
}
