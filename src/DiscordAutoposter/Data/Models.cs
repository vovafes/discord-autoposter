using System;

namespace DiscordAutoposter.Data
{
    public class AccountRecord
    {
        public int Id { get; set; }
        public string Token { get; set; }
        public string Name { get; set; }
        public string UserId { get; set; }
    }

    public class MessageJobRecord
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public int AccountId { get; set; }
        public string ServerId { get; set; }
        public string ServerName { get; set; }
        public string ChannelId { get; set; }
        public string ChannelName { get; set; }
        public string Content { get; set; }
        public int IntervalSeconds { get; set; } = 60;
        public bool AutoStart { get; set; }

        // Absolute file paths to attach (images, etc.), separated by "|".
        public string AttachmentPaths { get; set; } = "";

        public string[] GetAttachmentPathsArray() =>
            string.IsNullOrEmpty(AttachmentPaths)
                ? Array.Empty<string>()
                : AttachmentPaths.Split('|', StringSplitOptions.RemoveEmptyEntries);

        // --- Scheduler options, ported from the original app's Messages table ---

        public bool IsRandomInterval { get; set; }
        public int RandomIntervalFromSeconds { get; set; } = 60;
        public int RandomIntervalToSeconds { get; set; } = 120;

        public bool IsAntiSpam { get; set; }
        public int AntiSpamCheckCount { get; set; } = 10;

        public bool IsLimited { get; set; }
        public int LimitCount { get; set; } = 10;

        public bool IsAutoOff { get; set; }
        public DateTime AutoOffAt { get; set; } = DateTime.Now.AddHours(1);

        public bool IsDelayedStart { get; set; }
        public DateTime DelayedStartAt { get; set; } = DateTime.Now;

        public bool IsSchedule { get; set; }
        public TimeSpan ScheduleStart { get; set; } = TimeSpan.Zero;
        public TimeSpan ScheduleStop { get; set; } = TimeSpan.Zero;

        public bool DeleteAfterNext { get; set; }
    }

    public class SearchJobRecord
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public int AccountId { get; set; }
        public string ServerId { get; set; }
        public string ServerName { get; set; }
        public string ChannelId { get; set; }
        public string ChannelName { get; set; }
        public string Keywords { get; set; }
        public string IgnoreList { get; set; }
        public bool AutoStart { get; set; }
    }

    public class AppSettings
    {
        public bool AutoStartWithSystem { get; set; }
        public bool DesktopNotifyMessages { get; set; } = true;
        public bool DesktopNotifySearch { get; set; } = true;
        public bool ShowFullSearchText { get; set; } = true;
        public string Language { get; set; } = "en-US";
    }

    public class LogEntry
    {
        public DateTime Time { get; set; }
        public string Text { get; set; }
    }
}
