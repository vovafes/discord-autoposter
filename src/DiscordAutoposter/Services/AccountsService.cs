using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DiscordAutoposter.Data;
using DiscordAutoposter.Discord;

namespace DiscordAutoposter.Services
{
    // Keeps one DiscordControl (Discord API session) alive per stored account
    // so servers/channels only have to be fetched once and reused by both the
    // messaging and the search jobs.
    public class AccountsService
    {
        private readonly AppDatabase db;
        private readonly Dictionary<int, DiscordControl> controls = new Dictionary<int, DiscordControl>();

        public AccountsService(AppDatabase db)
        {
            this.db = db;
        }

        public DiscordControl Get(int accountId)
        {
            return controls.TryGetValue(accountId, out DiscordControl control) ? control : null;
        }

        public async Task<List<AccountRecord>> LoadAllAsync()
        {
            List<AccountRecord> accounts = db.GetAccounts();
            foreach (AccountRecord account in accounts)
            {
                await EnsureLoadedAsync(account);
            }
            return accounts;
        }

        private async Task EnsureLoadedAsync(AccountRecord account)
        {
            if (!controls.TryGetValue(account.Id, out DiscordControl control))
            {
                control = new DiscordControl(account.Token, account.Name, account.UserId);
                controls[account.Id] = control;
            }
            try
            {
                await control.LoadAccount();
                if (control.isActual && (account.Name != control.fullUserName || account.UserId != control.userID))
                {
                    account.Name = control.fullUserName;
                    account.UserId = control.userID;
                    db.UpdateAccount(account);
                }
            }
            catch
            {
                // Keep the previously stored name if Discord can't be reached right now.
            }
        }

        public async Task<AccountRecord> AddAsync(string token)
        {
            var control = new DiscordControl(token);
            await control.LoadAccount();
            if (!control.isActual)
            {
                throw new System.Exception("Discord did not accept this token. Double-check that it was copied correctly and hasn't expired.");
            }

            // If this Discord user is already stored (e.g. the token was pasted
            // again to refresh it), reuse the existing row instead of inserting
            // a duplicate - a new row would get a new Id and orphan every
            // autoposter/search job that already points at the old one.
            AccountRecord record = db.GetAccounts().FirstOrDefault(a => a.UserId == control.userID);
            if (record != null)
            {
                record.Token = control.token;
                record.Name = control.fullUserName;
                db.UpdateAccount(record);
            }
            else
            {
                record = new AccountRecord { Token = control.token, Name = control.fullUserName, UserId = control.userID };
                record.Id = db.AddAccount(record.Token, record.Name, record.UserId);
            }

            controls[record.Id] = control;
            return record;
        }

        public void Remove(int accountId)
        {
            db.DeleteAccount(accountId);
            controls.Remove(accountId);
        }

        public async Task EnsureServersLoadedAsync(int accountId)
        {
            DiscordControl control = Get(accountId);
            if (control == null) return;
            if (control.Servers.Count == 0)
            {
                await control.LoadServers();
            }
        }

        public async Task EnsureChannelsLoadedAsync(int accountId, int serverIndex)
        {
            DiscordControl control = Get(accountId);
            if (control == null) return;
            if (serverIndex < 0 || serverIndex >= control.Servers.Count) return;
            if (control.Servers[serverIndex].Categories.Count == 0)
            {
                await control.LoadChannels(serverIndex);
            }
        }
    }
}
