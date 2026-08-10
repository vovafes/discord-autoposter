using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DiscordAutoposter.Data;
using DiscordAutoposter.Discord;
using DiscordAutoposter.Localization;

namespace DiscordAutoposter.Services
{
    public class JobLogEventArgs : EventArgs
    {
        public bool IsSearchJob { get; set; }
        public int JobId { get; set; }
        public string Text { get; set; }
    }

    public class JobStateChangedEventArgs : EventArgs
    {
        public bool IsSearchJob { get; set; }
        public int JobId { get; set; }
        public bool IsRunning { get; set; }
    }

    // Runs the message-sending and channel-search background loops that used
    // to live inline inside ManagementPage.xaml.cs / SearchPage.xaml.cs in
    // the WPF app.
    public class JobRunnerService
    {
        private readonly AppDatabase db;
        private readonly AccountsService accounts;
        private readonly Dictionary<int, CancellationTokenSource> messageRuns = new Dictionary<int, CancellationTokenSource>();
        private readonly Dictionary<int, CancellationTokenSource> searchRuns = new Dictionary<int, CancellationTokenSource>();
        private readonly HashSet<string> seenMessageIds = new HashSet<string>();

        public event EventHandler<JobLogEventArgs> LogAdded;
        public event EventHandler<JobStateChangedEventArgs> StateChanged;

        public JobRunnerService(AppDatabase db, AccountsService accounts)
        {
            this.db = db;
            this.accounts = accounts;
        }

        public bool IsMessageJobRunning(int id) => messageRuns.ContainsKey(id);
        public bool IsSearchJobRunning(int id) => searchRuns.ContainsKey(id);

        private void Log(bool isSearch, int id, string text)
        {
            LogAdded?.Invoke(this, new JobLogEventArgs { IsSearchJob = isSearch, JobId = id, Text = text });
        }

        private void SetState(bool isSearch, int id, bool running)
        {
            StateChanged?.Invoke(this, new JobStateChangedEventArgs { IsSearchJob = isSearch, JobId = id, IsRunning = running });
        }

        // ---------- Message (autoposter) jobs ----------

        public void StartMessageJob(MessageJobRecord job)
        {
            if (messageRuns.ContainsKey(job.Id)) return;
            var cts = new CancellationTokenSource();
            messageRuns[job.Id] = cts;
            SetState(false, job.Id, true);
            _ = RunMessageJobAsync(job, cts.Token);
        }

        public void StopMessageJob(int id)
        {
            if (messageRuns.TryGetValue(id, out CancellationTokenSource cts))
            {
                cts.Cancel();
                messageRuns.Remove(id);
                SetState(false, id, false);
            }
        }

        // Mirrors the scheduling behaviour of the original app's
        // HttpRequestManager.Sending(): delayed start, a daily active-hours
        // window, an auto-off deadline, an anti-spam check that waits if the
        // account's own message is still visible, deleting the previous
        // message before sending the next one, a total-sends limit, and
        // either a fixed or a random interval between sends.
        private async Task RunMessageJobAsync(MessageJobRecord job, CancellationToken token)
        {
            DiscordControl control = accounts.Get(job.AccountId);
            if (control == null)
            {
                Log(false, job.Id, LocalizationManager.Get("log_account_not_loaded"));
                SetState(false, job.Id, false);
                return;
            }

            var random = new Random();
            string lastMessageId = "";
            int repeat = 0;

            try
            {
                if (job.IsDelayedStart && job.DelayedStartAt > DateTime.Now)
                {
                    TimeSpan wait = job.DelayedStartAt - DateTime.Now;
                    Log(false, job.Id, string.Format(LocalizationManager.Get("log_waiting_to_start"), job.DelayedStartAt.ToString("HH:mm:ss dd.MM")));
                    await Task.Delay(wait, token);
                }

                while (!token.IsCancellationRequested)
                {
                    MessageJobRecord current = db.GetMessageJob(job.Id) ?? job;

                    if (current.IsAutoOff && DateTime.Now >= current.AutoOffAt)
                    {
                        Log(false, job.Id, LocalizationManager.Get("log_autooff_reached"));
                        break;
                    }

                    if (current.IsSchedule)
                    {
                        DateTime windowStart = DateTime.Today + current.ScheduleStart;
                        DateTime windowStop = (current.ScheduleStop <= current.ScheduleStart ? DateTime.Today.AddDays(1) : DateTime.Today) + current.ScheduleStop;
                        DateTime now = DateTime.Now;
                        if (now < windowStart)
                        {
                            Log(false, job.Id, string.Format(LocalizationManager.Get("log_outside_hours_resume"), windowStart.ToString("HH:mm:ss")));
                            await Task.Delay(windowStart - now, token);
                        }
                        else if (now > windowStop)
                        {
                            DateTime nextStart = windowStart.AddDays(1);
                            Log(false, job.Id, string.Format(LocalizationManager.Get("log_outside_hours_resume"), nextStart.ToString("HH:mm:ss dd.MM")));
                            await Task.Delay(nextStart - now, token);
                        }
                    }

                    if (current.DeleteAfterNext && lastMessageId != "")
                    {
                        Log(false, job.Id, LocalizationManager.Get("log_deleting_previous"));
                        int deleteStatus = await control.DeleteMessage(current.ServerId, current.ChannelId, lastMessageId);
                        Log(false, job.Id, control.GetErrorText(deleteStatus));
                        lastMessageId = "";
                    }

                    if (current.IsAntiSpam)
                    {
                        bool loggedWaiting = false;
                        bool ownMessageStillVisible;
                        do
                        {
                            ownMessageStillVisible = false;
                            RequestAnswer recent = await control.GetMessages(current.ServerId, current.ChannelId, current.AntiSpamCheckCount.ToString());
                            if (recent.StatusCode < 300 && recent.Answer.Contains(control.userID))
                            {
                                ownMessageStillVisible = true;
                                if (!loggedWaiting)
                                {
                                    Log(false, job.Id, LocalizationManager.Get("log_antispam_waiting"));
                                    loggedWaiting = true;
                                }
                                await Task.Delay(TimeSpan.FromSeconds(100), token);
                            }
                        }
                        while (ownMessageStillVisible && !token.IsCancellationRequested);
                        if (token.IsCancellationRequested) break;
                    }

                    repeat++;
                    string[] attachments = current.GetAttachmentPathsArray();
                    int statusCode = attachments.Length > 0
                        ? await control.SendMessageWithFiles(current.ServerId, current.ChannelId, current.Content, attachments.ToList())
                        : await control.SendMessage(current.ServerId, current.ChannelId, current.Content);
                    Log(false, job.Id, $"[{DateTime.Now:HH:mm:ss}] {control.GetErrorText(statusCode, repeat)}");
                    bool sent = statusCode < 300;

                    if (current.DeleteAfterNext && sent)
                    {
                        RequestAnswer lastId = await control.GetLastMessageID(current.ServerId, current.ChannelId);
                        lastMessageId = lastId.StatusCode < 300 ? lastId.Answer : "";
                    }

                    if (current.IsLimited && repeat >= current.LimitCount)
                    {
                        Log(false, job.Id, LocalizationManager.Get("log_limit_reached"));
                        break;
                    }

                    TimeSpan delay = TimeSpan.FromSeconds(Math.Max(1, current.IntervalSeconds));
                    if (current.IsRandomInterval && current.RandomIntervalFromSeconds > 0 && current.RandomIntervalToSeconds > current.RandomIntervalFromSeconds)
                    {
                        delay = TimeSpan.FromSeconds(random.Next(current.RandomIntervalFromSeconds, current.RandomIntervalToSeconds));
                    }
                    Log(false, job.Id, string.Format(LocalizationManager.Get("log_next_send_at"), DateTime.Now.Add(delay).ToString("HH:mm:ss")));
                    await Task.Delay(delay, token);
                }
            }
            catch (TaskCanceledException)
            {
                // Stopped by the user - nothing to do.
            }
            catch (Exception ex)
            {
                Log(false, job.Id, $"[{DateTime.Now:HH:mm:ss}] Error: {ex.Message}");
            }
        }

        // ---------- Search jobs ----------

        public void StartSearchJob(SearchJobRecord job)
        {
            if (searchRuns.ContainsKey(job.Id)) return;
            var cts = new CancellationTokenSource();
            searchRuns[job.Id] = cts;
            SetState(true, job.Id, true);
            _ = RunSearchJobAsync(job, cts.Token);
        }

        public void StopSearchJob(int id)
        {
            if (searchRuns.TryGetValue(id, out CancellationTokenSource cts))
            {
                cts.Cancel();
                searchRuns.Remove(id);
                SetState(true, id, false);
            }
        }

        private async Task RunSearchJobAsync(SearchJobRecord job, CancellationToken token)
        {
            DiscordControl control = accounts.Get(job.AccountId);
            if (control == null)
            {
                Log(true, job.Id, LocalizationManager.Get("log_account_not_loaded_search"));
                SetState(true, job.Id, false);
                return;
            }

            string[] keywords = SplitList(job.Keywords);
            string[] ignore = SplitList(job.IgnoreList);

            while (!token.IsCancellationRequested)
            {
                try
                {
                    RequestAnswer answer = await control.GetMessages(job.ServerId, job.ChannelId, "50");
                    if (answer.StatusCode < 300)
                    {
                        dynamic messages = Newtonsoft.Json.JsonConvert.DeserializeObject(answer.Answer);
                        foreach (var message in messages)
                        {
                            string id = (string)message.id;
                            string content = (string)(message.content ?? "");
                            string key = job.Id + ":" + id;
                            if (seenMessageIds.Contains(key)) continue;
                            seenMessageIds.Add(key);

                            bool matches = keywords.Length == 0 || keywords.Any(k => content.Contains(k, StringComparison.OrdinalIgnoreCase));
                            bool ignored = ignore.Length > 0 && ignore.Any(k => content.Contains(k, StringComparison.OrdinalIgnoreCase));
                            if (matches && !ignored)
                            {
                                string author = (string)(message.author?.username ?? "unknown");
                                Log(true, job.Id, $"[{DateTime.Now:HH:mm:ss}] {author}: {content}");
                            }
                        }
                    }
                    else
                    {
                        Log(true, job.Id, $"[{DateTime.Now:HH:mm:ss}] {control.GetErrorText(answer.StatusCode)}");
                    }
                }
                catch (TaskCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    Log(true, job.Id, $"[{DateTime.Now:HH:mm:ss}] Error: {ex.Message}");
                }

                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(15), token);
                }
                catch (TaskCanceledException)
                {
                    break;
                }
            }
        }

        private static string[] SplitList(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return Array.Empty<string>();
            return raw.Split(new[] { ',', ';', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                       .Select(s => s.Trim())
                       .Where(s => s.Length > 0)
                       .ToArray();
        }

        public void StopAll()
        {
            foreach (var id in messageRuns.Keys.ToList()) StopMessageJob(id);
            foreach (var id in searchRuns.Keys.ToList()) StopSearchJob(id);
        }
    }
}
