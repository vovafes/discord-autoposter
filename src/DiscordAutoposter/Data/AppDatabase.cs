using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Data.Sqlite;

namespace DiscordAutoposter.Data
{
    // Cross-platform replacement for the WPF app's System.Data.SQLite based
    // DataBaseControl.cs. Stores everything under the user's home folder so
    // it works the same way on Windows, Linux and macOS.
    public class AppDatabase
    {
        private readonly string connectionString;

        public static string DataFolder =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DiscordAutoposter");

        public AppDatabase()
        {
            Directory.CreateDirectory(DataFolder);
            string dbPath = Path.Combine(DataFolder, "data.db");
            connectionString = $"Data Source={dbPath}";
            Initialize();
        }

        private SqliteConnection Open()
        {
            var connection = new SqliteConnection(connectionString);
            connection.Open();
            return connection;
        }

        private void Initialize()
        {
            using SqliteConnection connection = Open();
            Exec(connection, @"CREATE TABLE IF NOT EXISTS Accounts (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Token TEXT NOT NULL,
                Name TEXT,
                UserId TEXT
            )");

            Exec(connection, @"CREATE TABLE IF NOT EXISTS MessageJobs (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Name TEXT,
                AccountId INTEGER NOT NULL,
                ServerId TEXT, ServerName TEXT,
                ChannelId TEXT, ChannelName TEXT,
                Content TEXT,
                IntervalSeconds INTEGER NOT NULL DEFAULT 60,
                AutoStart INTEGER NOT NULL DEFAULT 0,
                AttachmentPaths TEXT NOT NULL DEFAULT ''
            )");
            EnsureColumn(connection, "MessageJobs", "AttachmentPaths", "TEXT NOT NULL DEFAULT ''");
            EnsureColumn(connection, "MessageJobs", "IsRandomInterval", "INTEGER NOT NULL DEFAULT 0");
            EnsureColumn(connection, "MessageJobs", "RandomIntervalFromSeconds", "INTEGER NOT NULL DEFAULT 60");
            EnsureColumn(connection, "MessageJobs", "RandomIntervalToSeconds", "INTEGER NOT NULL DEFAULT 120");
            EnsureColumn(connection, "MessageJobs", "IsAntiSpam", "INTEGER NOT NULL DEFAULT 0");
            EnsureColumn(connection, "MessageJobs", "AntiSpamCheckCount", "INTEGER NOT NULL DEFAULT 10");
            EnsureColumn(connection, "MessageJobs", "IsLimited", "INTEGER NOT NULL DEFAULT 0");
            EnsureColumn(connection, "MessageJobs", "LimitCount", "INTEGER NOT NULL DEFAULT 10");
            EnsureColumn(connection, "MessageJobs", "IsAutoOff", "INTEGER NOT NULL DEFAULT 0");
            EnsureColumn(connection, "MessageJobs", "AutoOffAt", "TEXT NOT NULL DEFAULT ''");
            EnsureColumn(connection, "MessageJobs", "IsDelayedStart", "INTEGER NOT NULL DEFAULT 0");
            EnsureColumn(connection, "MessageJobs", "DelayedStartAt", "TEXT NOT NULL DEFAULT ''");
            EnsureColumn(connection, "MessageJobs", "IsSchedule", "INTEGER NOT NULL DEFAULT 0");
            EnsureColumn(connection, "MessageJobs", "ScheduleStart", "TEXT NOT NULL DEFAULT '00:00:00'");
            EnsureColumn(connection, "MessageJobs", "ScheduleStop", "TEXT NOT NULL DEFAULT '00:00:00'");
            EnsureColumn(connection, "MessageJobs", "DeleteAfterNext", "INTEGER NOT NULL DEFAULT 0");

            Exec(connection, @"CREATE TABLE IF NOT EXISTS SearchJobs (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Name TEXT,
                AccountId INTEGER NOT NULL,
                ServerId TEXT, ServerName TEXT,
                ChannelId TEXT, ChannelName TEXT,
                Keywords TEXT,
                IgnoreList TEXT,
                AutoStart INTEGER NOT NULL DEFAULT 0
            )");

            Exec(connection, @"CREATE TABLE IF NOT EXISTS Settings (
                AutoStartWithSystem INTEGER NOT NULL DEFAULT 0,
                DesktopNotifyMessages INTEGER NOT NULL DEFAULT 1,
                DesktopNotifySearch INTEGER NOT NULL DEFAULT 1,
                ShowFullSearchText INTEGER NOT NULL DEFAULT 1
            )");
            EnsureColumn(connection, "Settings", "Language", "TEXT NOT NULL DEFAULT 'en-US'");

            using SqliteCommand check = connection.CreateCommand();
            check.CommandText = "SELECT COUNT(*) FROM Settings";
            long count = (long)check.ExecuteScalar();
            if (count == 0)
            {
                Exec(connection, "INSERT INTO Settings (AutoStartWithSystem, DesktopNotifyMessages, DesktopNotifySearch, ShowFullSearchText, Language) VALUES (0, 1, 1, 1, 'en-US')");
            }
        }

        private static void Exec(SqliteConnection connection, string sql)
        {
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText = sql;
            command.ExecuteNonQuery();
        }

        // SQLite has no "ADD COLUMN IF NOT EXISTS", so existing databases from
        // older versions of the app are migrated by checking PRAGMA table_info first.
        private static void EnsureColumn(SqliteConnection connection, string table, string column, string columnDefinition)
        {
            using (SqliteCommand check = connection.CreateCommand())
            {
                check.CommandText = $"PRAGMA table_info({table})";
                using SqliteDataReader reader = check.ExecuteReader();
                while (reader.Read())
                {
                    if (string.Equals(reader.GetString(1), column, System.StringComparison.OrdinalIgnoreCase))
                    {
                        return;
                    }
                }
            }
            Exec(connection, $"ALTER TABLE {table} ADD COLUMN {column} {columnDefinition}");
        }

        // ---- Accounts ----

        public List<AccountRecord> GetAccounts()
        {
            var result = new List<AccountRecord>();
            using SqliteConnection connection = Open();
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText = "SELECT Id, Token, Name, UserId FROM Accounts";
            using SqliteDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                result.Add(new AccountRecord
                {
                    Id = reader.GetInt32(0),
                    Token = reader.GetString(1),
                    Name = reader.IsDBNull(2) ? "" : reader.GetString(2),
                    UserId = reader.IsDBNull(3) ? "" : reader.GetString(3),
                });
            }
            return result;
        }

        public int AddAccount(string token, string name, string userId)
        {
            using SqliteConnection connection = Open();
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText = "INSERT INTO Accounts (Token, Name, UserId) VALUES (@t, @n, @u); SELECT last_insert_rowid();";
            command.Parameters.AddWithValue("@t", token);
            command.Parameters.AddWithValue("@n", name ?? "");
            command.Parameters.AddWithValue("@u", userId ?? "");
            return Convert.ToInt32((long)command.ExecuteScalar());
        }

        public void UpdateAccount(AccountRecord account)
        {
            using SqliteConnection connection = Open();
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText = "UPDATE Accounts SET Token = @t, Name = @n, UserId = @u WHERE Id = @id";
            command.Parameters.AddWithValue("@t", account.Token);
            command.Parameters.AddWithValue("@n", account.Name ?? "");
            command.Parameters.AddWithValue("@u", account.UserId ?? "");
            command.Parameters.AddWithValue("@id", account.Id);
            command.ExecuteNonQuery();
        }

        public void DeleteAccount(int id)
        {
            using SqliteConnection connection = Open();
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText = "DELETE FROM Accounts WHERE Id = @id";
            command.Parameters.AddWithValue("@id", id);
            command.ExecuteNonQuery();
        }

        // ---- Message jobs ----

        public MessageJobRecord GetMessageJob(int id) => GetMessageJobs().FirstOrDefault(j => j.Id == id);

        public List<MessageJobRecord> GetMessageJobs()
        {
            var result = new List<MessageJobRecord>();
            using SqliteConnection connection = Open();
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText = @"SELECT Id, Name, AccountId, ServerId, ServerName, ChannelId, ChannelName, Content,
                IntervalSeconds, AutoStart, AttachmentPaths,
                IsRandomInterval, RandomIntervalFromSeconds, RandomIntervalToSeconds,
                IsAntiSpam, AntiSpamCheckCount, IsLimited, LimitCount,
                IsAutoOff, AutoOffAt, IsDelayedStart, DelayedStartAt,
                IsSchedule, ScheduleStart, ScheduleStop, DeleteAfterNext
                FROM MessageJobs";
            using SqliteDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                result.Add(new MessageJobRecord
                {
                    Id = reader.GetInt32(0),
                    Name = reader.IsDBNull(1) ? "" : reader.GetString(1),
                    AccountId = reader.GetInt32(2),
                    ServerId = reader.IsDBNull(3) ? "" : reader.GetString(3),
                    ServerName = reader.IsDBNull(4) ? "" : reader.GetString(4),
                    ChannelId = reader.IsDBNull(5) ? "" : reader.GetString(5),
                    ChannelName = reader.IsDBNull(6) ? "" : reader.GetString(6),
                    Content = reader.IsDBNull(7) ? "" : reader.GetString(7),
                    IntervalSeconds = reader.GetInt32(8),
                    AutoStart = reader.GetInt32(9) != 0,
                    AttachmentPaths = reader.IsDBNull(10) ? "" : reader.GetString(10),
                    IsRandomInterval = reader.GetInt32(11) != 0,
                    RandomIntervalFromSeconds = reader.GetInt32(12),
                    RandomIntervalToSeconds = reader.GetInt32(13),
                    IsAntiSpam = reader.GetInt32(14) != 0,
                    AntiSpamCheckCount = reader.GetInt32(15),
                    IsLimited = reader.GetInt32(16) != 0,
                    LimitCount = reader.GetInt32(17),
                    IsAutoOff = reader.GetInt32(18) != 0,
                    AutoOffAt = ParseDateTime(reader, 19),
                    IsDelayedStart = reader.GetInt32(20) != 0,
                    DelayedStartAt = ParseDateTime(reader, 21),
                    IsSchedule = reader.GetInt32(22) != 0,
                    ScheduleStart = ParseTimeSpan(reader, 23),
                    ScheduleStop = ParseTimeSpan(reader, 24),
                    DeleteAfterNext = reader.GetInt32(25) != 0,
                });
            }
            return result;
        }

        private static DateTime ParseDateTime(SqliteDataReader reader, int index)
        {
            string raw = reader.IsDBNull(index) ? "" : reader.GetString(index);
            return DateTime.TryParse(raw, System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.RoundtripKind, out DateTime value) ? value : DateTime.Now;
        }

        private static TimeSpan ParseTimeSpan(SqliteDataReader reader, int index)
        {
            string raw = reader.IsDBNull(index) ? "" : reader.GetString(index);
            return TimeSpan.TryParse(raw, System.Globalization.CultureInfo.InvariantCulture, out TimeSpan value) ? value : TimeSpan.Zero;
        }

        public int SaveMessageJob(MessageJobRecord job)
        {
            using SqliteConnection connection = Open();
            using SqliteCommand command = connection.CreateCommand();
            if (job.Id == 0)
            {
                command.CommandText = @"INSERT INTO MessageJobs
                    (Name, AccountId, ServerId, ServerName, ChannelId, ChannelName, Content, IntervalSeconds, AutoStart, AttachmentPaths,
                     IsRandomInterval, RandomIntervalFromSeconds, RandomIntervalToSeconds,
                     IsAntiSpam, AntiSpamCheckCount, IsLimited, LimitCount,
                     IsAutoOff, AutoOffAt, IsDelayedStart, DelayedStartAt,
                     IsSchedule, ScheduleStart, ScheduleStop, DeleteAfterNext)
                    VALUES (@name, @accountId, @serverId, @serverName, @channelId, @channelName, @content, @interval, @autoStart, @attachments,
                     @isRandomInterval, @randomFrom, @randomTo,
                     @isAntiSpam, @antiSpamCount, @isLimited, @limitCount,
                     @isAutoOff, @autoOffAt, @isDelayedStart, @delayedStartAt,
                     @isSchedule, @scheduleStart, @scheduleStop, @deleteAfterNext);
                    SELECT last_insert_rowid();";
            }
            else
            {
                command.CommandText = @"UPDATE MessageJobs SET
                    Name=@name, AccountId=@accountId, ServerId=@serverId, ServerName=@serverName,
                    ChannelId=@channelId, ChannelName=@channelName, Content=@content,
                    IntervalSeconds=@interval, AutoStart=@autoStart, AttachmentPaths=@attachments,
                    IsRandomInterval=@isRandomInterval, RandomIntervalFromSeconds=@randomFrom, RandomIntervalToSeconds=@randomTo,
                    IsAntiSpam=@isAntiSpam, AntiSpamCheckCount=@antiSpamCount, IsLimited=@isLimited, LimitCount=@limitCount,
                    IsAutoOff=@isAutoOff, AutoOffAt=@autoOffAt, IsDelayedStart=@isDelayedStart, DelayedStartAt=@delayedStartAt,
                    IsSchedule=@isSchedule, ScheduleStart=@scheduleStart, ScheduleStop=@scheduleStop, DeleteAfterNext=@deleteAfterNext
                    WHERE Id=@id";
                command.Parameters.AddWithValue("@id", job.Id);
            }
            command.Parameters.AddWithValue("@name", job.Name ?? "");
            command.Parameters.AddWithValue("@accountId", job.AccountId);
            command.Parameters.AddWithValue("@serverId", job.ServerId ?? "");
            command.Parameters.AddWithValue("@serverName", job.ServerName ?? "");
            command.Parameters.AddWithValue("@channelId", job.ChannelId ?? "");
            command.Parameters.AddWithValue("@channelName", job.ChannelName ?? "");
            command.Parameters.AddWithValue("@content", job.Content ?? "");
            command.Parameters.AddWithValue("@interval", job.IntervalSeconds);
            command.Parameters.AddWithValue("@autoStart", job.AutoStart ? 1 : 0);
            command.Parameters.AddWithValue("@attachments", job.AttachmentPaths ?? "");
            command.Parameters.AddWithValue("@isRandomInterval", job.IsRandomInterval ? 1 : 0);
            command.Parameters.AddWithValue("@randomFrom", job.RandomIntervalFromSeconds);
            command.Parameters.AddWithValue("@randomTo", job.RandomIntervalToSeconds);
            command.Parameters.AddWithValue("@isAntiSpam", job.IsAntiSpam ? 1 : 0);
            command.Parameters.AddWithValue("@antiSpamCount", job.AntiSpamCheckCount);
            command.Parameters.AddWithValue("@isLimited", job.IsLimited ? 1 : 0);
            command.Parameters.AddWithValue("@limitCount", job.LimitCount);
            command.Parameters.AddWithValue("@isAutoOff", job.IsAutoOff ? 1 : 0);
            command.Parameters.AddWithValue("@autoOffAt", job.AutoOffAt.ToString("o", System.Globalization.CultureInfo.InvariantCulture));
            command.Parameters.AddWithValue("@isDelayedStart", job.IsDelayedStart ? 1 : 0);
            command.Parameters.AddWithValue("@delayedStartAt", job.DelayedStartAt.ToString("o", System.Globalization.CultureInfo.InvariantCulture));
            command.Parameters.AddWithValue("@isSchedule", job.IsSchedule ? 1 : 0);
            command.Parameters.AddWithValue("@scheduleStart", job.ScheduleStart.ToString());
            command.Parameters.AddWithValue("@scheduleStop", job.ScheduleStop.ToString());
            command.Parameters.AddWithValue("@deleteAfterNext", job.DeleteAfterNext ? 1 : 0);

            if (job.Id == 0)
            {
                job.Id = Convert.ToInt32((long)command.ExecuteScalar());
            }
            else
            {
                command.ExecuteNonQuery();
            }
            return job.Id;
        }

        public void DeleteMessageJob(int id)
        {
            using SqliteConnection connection = Open();
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText = "DELETE FROM MessageJobs WHERE Id = @id";
            command.Parameters.AddWithValue("@id", id);
            command.ExecuteNonQuery();
        }

        // ---- Search jobs ----

        public List<SearchJobRecord> GetSearchJobs()
        {
            var result = new List<SearchJobRecord>();
            using SqliteConnection connection = Open();
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText = "SELECT Id, Name, AccountId, ServerId, ServerName, ChannelId, ChannelName, Keywords, IgnoreList, AutoStart FROM SearchJobs";
            using SqliteDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                result.Add(new SearchJobRecord
                {
                    Id = reader.GetInt32(0),
                    Name = reader.IsDBNull(1) ? "" : reader.GetString(1),
                    AccountId = reader.GetInt32(2),
                    ServerId = reader.IsDBNull(3) ? "" : reader.GetString(3),
                    ServerName = reader.IsDBNull(4) ? "" : reader.GetString(4),
                    ChannelId = reader.IsDBNull(5) ? "" : reader.GetString(5),
                    ChannelName = reader.IsDBNull(6) ? "" : reader.GetString(6),
                    Keywords = reader.IsDBNull(7) ? "" : reader.GetString(7),
                    IgnoreList = reader.IsDBNull(8) ? "" : reader.GetString(8),
                    AutoStart = reader.GetInt32(9) != 0,
                });
            }
            return result;
        }

        public int SaveSearchJob(SearchJobRecord job)
        {
            using SqliteConnection connection = Open();
            using SqliteCommand command = connection.CreateCommand();
            if (job.Id == 0)
            {
                command.CommandText = @"INSERT INTO SearchJobs
                    (Name, AccountId, ServerId, ServerName, ChannelId, ChannelName, Keywords, IgnoreList, AutoStart)
                    VALUES (@name, @accountId, @serverId, @serverName, @channelId, @channelName, @keywords, @ignoreList, @autoStart);
                    SELECT last_insert_rowid();";
            }
            else
            {
                command.CommandText = @"UPDATE SearchJobs SET
                    Name=@name, AccountId=@accountId, ServerId=@serverId, ServerName=@serverName,
                    ChannelId=@channelId, ChannelName=@channelName, Keywords=@keywords,
                    IgnoreList=@ignoreList, AutoStart=@autoStart WHERE Id=@id";
                command.Parameters.AddWithValue("@id", job.Id);
            }
            command.Parameters.AddWithValue("@name", job.Name ?? "");
            command.Parameters.AddWithValue("@accountId", job.AccountId);
            command.Parameters.AddWithValue("@serverId", job.ServerId ?? "");
            command.Parameters.AddWithValue("@serverName", job.ServerName ?? "");
            command.Parameters.AddWithValue("@channelId", job.ChannelId ?? "");
            command.Parameters.AddWithValue("@channelName", job.ChannelName ?? "");
            command.Parameters.AddWithValue("@keywords", job.Keywords ?? "");
            command.Parameters.AddWithValue("@ignoreList", job.IgnoreList ?? "");
            command.Parameters.AddWithValue("@autoStart", job.AutoStart ? 1 : 0);

            if (job.Id == 0)
            {
                job.Id = Convert.ToInt32((long)command.ExecuteScalar());
            }
            else
            {
                command.ExecuteNonQuery();
            }
            return job.Id;
        }

        public void DeleteSearchJob(int id)
        {
            using SqliteConnection connection = Open();
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText = "DELETE FROM SearchJobs WHERE Id = @id";
            command.Parameters.AddWithValue("@id", id);
            command.ExecuteNonQuery();
        }

        // ---- Settings ----

        public AppSettings GetSettings()
        {
            using SqliteConnection connection = Open();
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText = "SELECT AutoStartWithSystem, DesktopNotifyMessages, DesktopNotifySearch, ShowFullSearchText, Language FROM Settings LIMIT 1";
            using SqliteDataReader reader = command.ExecuteReader();
            if (reader.Read())
            {
                return new AppSettings
                {
                    AutoStartWithSystem = reader.GetInt32(0) != 0,
                    DesktopNotifyMessages = reader.GetInt32(1) != 0,
                    DesktopNotifySearch = reader.GetInt32(2) != 0,
                    ShowFullSearchText = reader.GetInt32(3) != 0,
                    Language = reader.IsDBNull(4) || string.IsNullOrEmpty(reader.GetString(4)) ? "en-US" : reader.GetString(4),
                };
            }
            return new AppSettings();
        }

        public void SaveSettings(AppSettings settings)
        {
            using SqliteConnection connection = Open();
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText = @"UPDATE Settings SET
                AutoStartWithSystem=@a, DesktopNotifyMessages=@m, DesktopNotifySearch=@s, ShowFullSearchText=@f, Language=@l";
            command.Parameters.AddWithValue("@a", settings.AutoStartWithSystem ? 1 : 0);
            command.Parameters.AddWithValue("@m", settings.DesktopNotifyMessages ? 1 : 0);
            command.Parameters.AddWithValue("@s", settings.DesktopNotifySearch ? 1 : 0);
            command.Parameters.AddWithValue("@f", settings.ShowFullSearchText ? 1 : 0);
            command.Parameters.AddWithValue("@l", settings.Language ?? "en-US");
            command.ExecuteNonQuery();
        }
    }
}
