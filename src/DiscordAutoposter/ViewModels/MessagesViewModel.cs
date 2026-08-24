using System.Collections.Generic;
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
    public partial class MessageJobItemViewModel : ViewModelBase
    {
        public MessageJobRecord Record { get; }

        public string Name => Record.Name;
        public string Destination => $"{Record.ServerName} / #{Record.ChannelName}";
        public int IntervalSeconds => Record.IntervalSeconds;
        public int AttachmentCount => Record.GetAttachmentPathsArray().Length;
        public bool HasAttachments => AttachmentCount > 0;
        public string IntervalDisplay => string.Format(LocalizationManager.Get("messages_every_seconds"), IntervalSeconds);
        public string AttachmentText => string.Format(LocalizationManager.Get("messages_attachment_count"), AttachmentCount);

        [ObservableProperty]
        private bool isRunning;

        [ObservableProperty]
        private string lastLog = "";

        public MessageJobItemViewModel(MessageJobRecord record)
        {
            Record = record;
            LocalizationManager.LanguageChanged += (_, _) =>
            {
                OnPropertyChanged(nameof(IntervalDisplay));
                OnPropertyChanged(nameof(AttachmentText));
            };
        }

        // Called after Record's fields are mutated in place by an edit, since
        // the bound properties above all read straight through to Record.
        public void Refresh()
        {
            OnPropertyChanged(nameof(Name));
            OnPropertyChanged(nameof(Destination));
            OnPropertyChanged(nameof(IntervalSeconds));
            OnPropertyChanged(nameof(IntervalDisplay));
            OnPropertyChanged(nameof(AttachmentCount));
            OnPropertyChanged(nameof(HasAttachments));
            OnPropertyChanged(nameof(AttachmentText));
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

        public string PreviewAccountName => string.IsNullOrEmpty(SelectedAccount?.Name)
            ? LocalizationManager.Get("messages_preview_your_account")
            : SelectedAccount.Name;

        [ObservableProperty]
        private Bitmap previewAccountAvatar;

        public bool HasPreviewAccountAvatar => PreviewAccountAvatar != null;

        partial void OnPreviewAccountAvatarChanged(Bitmap value) => OnPropertyChanged(nameof(HasPreviewAccountAvatar));
        public string PreviewContent => string.IsNullOrEmpty(NewJobContent)
            ? LocalizationManager.Get("messages_preview_placeholder")
            : NewJobContent;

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

        [ObservableProperty]
        private int editingJobId;

        public bool IsEditingJob => EditingJobId != 0;
        public string FormTitle => IsEditingJob ? LocalizationManager.Get("messages_edit_job_title") : LocalizationManager.Get("messages_new_job_title");
        public string SaveButtonText => IsEditingJob ? LocalizationManager.Get("messages_save_button") : LocalizationManager.Get("messages_create_button");

        // Set while EditJobAsync is populating Account/Server/Channel from a
        // job's saved record, so the usual OnSelectedXChanged handlers below
        // don't also kick off their own (redundant, racy) network reloads.
        private bool suppressSelectionHandlers;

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

            LocalizationManager.LanguageChanged += (_, _) =>
            {
                OnPropertyChanged(nameof(PreviewAccountName));
                OnPropertyChanged(nameof(PreviewContent));
                OnPropertyChanged(nameof(FormTitle));
                OnPropertyChanged(nameof(SaveButtonText));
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

        partial void OnNewJobContentChanged(string value) => OnPropertyChanged(nameof(PreviewContent));

        partial void OnEditingJobIdChanged(int value)
        {
            OnPropertyChanged(nameof(IsEditingJob));
            OnPropertyChanged(nameof(FormTitle));
            OnPropertyChanged(nameof(SaveButtonText));
        }

        async partial void OnSelectedAccountChanged(AccountItemViewModel value)
        {
            if (suppressSelectionHandlers) return;
            OnPropertyChanged(nameof(PreviewAccountName));
            PreviewAccountAvatar = null;
            Servers.Clear();
            Channels.Clear();
            if (value == null) return;

            StatusMessage = LocalizationManager.Get("status_loading_servers");
            await accountsService.EnsureServersLoadedAsync(value.Id);
            DiscordControl control = accountsService.Get(value.Id);
            if (control != null)
            {
                foreach (Server server in control.Servers) Servers.Add(server);
                PreviewAccountAvatar = await AvatarLoader.LoadAsync(control.userID, control.avatar);
            }
            StatusMessage = Servers.Count == 0 ? LocalizationManager.Get("status_no_servers") : "";
        }

        async partial void OnSelectedServerChanged(Server value)
        {
            if (suppressSelectionHandlers) return;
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

        private void ApplyFormTo(MessageJobRecord record)
        {
            record.Name = string.IsNullOrWhiteSpace(NewJobName) ? $"#{SelectedChannel.ChannelName}" : NewJobName;
            record.AccountId = SelectedAccount.Id;
            record.ServerId = SelectedChannel.ServerId;
            record.ServerName = SelectedChannel.ServerName;
            record.ChannelId = SelectedChannel.ChannelId;
            record.ChannelName = SelectedChannel.ChannelName;
            record.Content = NewJobContent;
            record.IntervalSeconds = NewJobIntervalSeconds <= 0 ? 60 : NewJobIntervalSeconds;
            record.AttachmentPaths = string.Join("|", NewJobAttachments);
            record.IsRandomInterval = NewJobIsRandomInterval;
            record.RandomIntervalFromSeconds = NewJobRandomIntervalFromSeconds;
            record.RandomIntervalToSeconds = NewJobRandomIntervalToSeconds;
            record.IsAntiSpam = NewJobIsAntiSpam;
            record.AntiSpamCheckCount = NewJobAntiSpamCheckCount;
            record.IsLimited = NewJobIsLimited;
            record.LimitCount = NewJobLimitCount;
            record.IsAutoOff = NewJobIsAutoOff;
            record.AutoOffAt = (NewJobAutoOffDate ?? System.DateTimeOffset.Now).Date + (NewJobAutoOffTime ?? System.TimeSpan.Zero);
            record.IsDelayedStart = NewJobIsDelayedStart;
            record.DelayedStartAt = (NewJobDelayedStartDate ?? System.DateTimeOffset.Now).Date + (NewJobDelayedStartTime ?? System.TimeSpan.Zero);
            record.IsSchedule = NewJobIsSchedule;
            record.ScheduleStart = NewJobScheduleStart ?? System.TimeSpan.Zero;
            record.ScheduleStop = NewJobScheduleStop ?? System.TimeSpan.Zero;
            record.DeleteAfterNext = NewJobDeleteAfterNext;
        }

        private void ResetForm()
        {
            EditingJobId = 0;
            NewJobName = "";
            NewJobContent = "";
            NewJobAttachments.Clear();
        }

        [RelayCommand]
        private void CreateJob()
        {
            if (SelectedAccount == null || SelectedChannel == null || string.IsNullOrWhiteSpace(NewJobContent))
            {
                StatusMessage = LocalizationManager.Get("messages_status_pick_first");
                return;
            }

            if (EditingJobId != 0)
            {
                MessageJobItemViewModel existing = Jobs.FirstOrDefault(j => j.Record.Id == EditingJobId);
                if (existing == null)
                {
                    ResetForm();
                    return;
                }

                ApplyFormTo(existing.Record);
                db.SaveMessageJob(existing.Record);
                existing.Refresh();

                ResetForm();
                StatusMessage = LocalizationManager.Get("messages_status_updated");
                return;
            }

            var record = new MessageJobRecord();
            ApplyFormTo(record);
            db.SaveMessageJob(record);
            Jobs.Add(new MessageJobItemViewModel(record));

            ResetForm();
            StatusMessage = LocalizationManager.Get("messages_status_created");
        }

        [RelayCommand]
        private void CancelEdit()
        {
            ResetForm();
            StatusMessage = "";
        }

        [RelayCommand]
        private async Task EditJob(MessageJobItemViewModel job)
        {
            if (job == null) return;
            MessageJobRecord record = job.Record;

            EditingJobId = record.Id;
            NewJobName = record.Name;
            NewJobContent = record.Content;
            NewJobIntervalSeconds = record.IntervalSeconds;
            NewJobIsRandomInterval = record.IsRandomInterval;
            NewJobRandomIntervalFromSeconds = record.RandomIntervalFromSeconds;
            NewJobRandomIntervalToSeconds = record.RandomIntervalToSeconds;
            NewJobIsAntiSpam = record.IsAntiSpam;
            NewJobAntiSpamCheckCount = record.AntiSpamCheckCount;
            NewJobIsLimited = record.IsLimited;
            NewJobLimitCount = record.LimitCount;
            NewJobIsAutoOff = record.IsAutoOff;
            NewJobAutoOffDate = record.AutoOffAt;
            NewJobAutoOffTime = record.AutoOffAt.TimeOfDay;
            NewJobIsDelayedStart = record.IsDelayedStart;
            NewJobDelayedStartDate = record.DelayedStartAt;
            NewJobDelayedStartTime = record.DelayedStartAt.TimeOfDay;
            NewJobIsSchedule = record.IsSchedule;
            NewJobScheduleStart = record.ScheduleStart;
            NewJobScheduleStop = record.ScheduleStop;
            NewJobDeleteAfterNext = record.DeleteAfterNext;
            if (record.IsAutoOff || record.IsDelayedStart || record.IsRandomInterval || record.IsAntiSpam ||
                record.IsLimited || record.IsSchedule || record.DeleteAfterNext)
            {
                ShowAdvancedOptions = true;
            }

            NewJobAttachments.Clear();
            foreach (string path in record.GetAttachmentPathsArray())
            {
                NewJobAttachments.Add(path);
            }

            suppressSelectionHandlers = true;
            try
            {
                AccountItemViewModel account = Accounts.FirstOrDefault(a => a.Id == record.AccountId);
                SelectedAccount = account;
                OnPropertyChanged(nameof(PreviewAccountName));
                PreviewAccountAvatar = null;
                Servers.Clear();
                Channels.Clear();
                SelectedServer = null;
                SelectedChannel = null;

                if (account == null)
                {
                    StatusMessage = LocalizationManager.Get("messages_status_edit_account_missing");
                    return;
                }

                await accountsService.EnsureServersLoadedAsync(account.Id);
                DiscordControl control = accountsService.Get(account.Id);
                if (control != null)
                {
                    foreach (Server server in control.Servers) Servers.Add(server);
                    PreviewAccountAvatar = await AvatarLoader.LoadAsync(control.userID, control.avatar);
                }

                Server matchedServer = Servers.FirstOrDefault(s => s.ID == record.ServerId);
                SelectedServer = matchedServer;
                if (matchedServer == null)
                {
                    StatusMessage = "";
                    return;
                }

                int index = Servers.IndexOf(matchedServer);
                await accountsService.EnsureChannelsLoadedAsync(account.Id, index);
                foreach (Category category in matchedServer.Categories)
                {
                    foreach (Channel channel in category.Channels)
                    {
                        Channels.Add(new ChannelOption
                        {
                            ServerId = matchedServer.ID,
                            ServerName = matchedServer.Name,
                            ChannelId = channel.ID,
                            ChannelName = channel.Name,
                            CategoryName = category.Name,
                        });
                    }
                }
                SelectedChannel = Channels.FirstOrDefault(c => c.ChannelId == record.ChannelId);
                StatusMessage = "";
            }
            finally
            {
                suppressSelectionHandlers = false;
            }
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
            if (EditingJobId == job.Record.Id) ResetForm();
        }
    }
}
