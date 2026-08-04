using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;

namespace DiscordAutoposter.Discord
{
    // Cross-platform port of the original WPF app's Libs/DiscordControl.cs.
    // Uses HttpClient instead of HttpWebRequest and talks to the current
    // Discord API (v10) instead of the deprecated discordapp.com/api/v6 host.
    public class DiscordControl
    {
        private static readonly HttpClient Http = new HttpClient();

        public string token = "";
        public string userID = "";
        public string userName = "";
        public string fullUserName { get; set; }
        public string discriminator = "";
        public string avatar = "";
        public bool isActual = false;
        public List<Server> Servers = new List<Server>();

        private const string ApiBase = "https://discord.com/api/v10";
        private const string Referer = "https://discord.com/channels/";
        private const string UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/124.0.0.0 Safari/537.36";

        public bool isServerLoading = false;
        public bool isChannelsLoading = false;
        public DateTime LastUpdate = DateTime.MinValue;

        public DiscordControl(string Token, string UserName = "", string UserID = "")
        {
            token = Token.Replace("\"", "");
            userName = UserName;
            userID = UserID;
        }

        private HttpRequestMessage BuildRequest(HttpMethod method, string url, string refererPath = null)
        {
            var request = new HttpRequestMessage(method, url);
            request.Headers.TryAddWithoutValidation("Authorization", token);
            request.Headers.UserAgent.ParseAdd(UserAgent);
            if (refererPath != null)
            {
                request.Headers.Referrer = new Uri(Referer + refererPath);
            }
            return request;
        }

        private static async Task<RequestAnswer> ExecuteAsync(HttpRequestMessage request)
        {
            var answer = new RequestAnswer();
            try
            {
                using (HttpResponseMessage response = await Http.SendAsync(request))
                {
                    answer.StatusCode = (int)response.StatusCode;
                    answer.Answer = await response.Content.ReadAsStringAsync();
                }
            }
            catch (Exception)
            {
                answer.StatusCode = 500;
                answer.Answer = Strings.Get("error500");
            }
            return answer;
        }

        public async Task LoadAccount()
        {
            RequestAnswer answer = await GetUserInfoByToken(token);
            string json = answer.Answer;
            string errorKey = Strings.Get("error");

            if (answer.StatusCode >= 300 && userName != "")
            {
                isActual = false;
                if (!userName.Contains(Strings.Get("error_loading")))
                    fullUserName = userName + " " + Strings.Get("error_loading");
                else
                    fullUserName = userName;
            }
            else if (answer.StatusCode >= 300)
            {
                throw new Exception(json);
            }
            else
            {
                var userInfo = new DiscordUser(json);
                userName = userInfo.Username;
                discriminator = userInfo.Discriminator;
                userID = userInfo.UserId;
                avatar = userInfo.Avatar;
                fullUserName = (discriminator != "" && discriminator != "0")
                    ? userName + "#" + discriminator
                    : userName;
                isActual = true;
            }
        }

        public async Task<RequestAnswer> LoadUserInfo(string Token)
        {
            RequestAnswer answer = await GetUserInfoByToken(Token.Replace("\"", ""));
            if (answer.StatusCode < 300)
            {
                var userInfo = new DiscordUser(answer.Answer);
                token = Token.Replace("\"", "");
                discriminator = userInfo.Discriminator;
                userName = userInfo.Username;
                userID = userInfo.UserId;
                avatar = userInfo.Avatar;
                fullUserName = (discriminator != "" && discriminator != "0")
                    ? userName + "#" + discriminator
                    : userName;
                isActual = true;
            }
            return answer;
        }

        public async Task<RequestAnswer> GetUserInfoByToken(string Token)
        {
            var request = new HttpRequestMessage(HttpMethod.Get, $"{ApiBase}/users/@me");
            request.Headers.TryAddWithoutValidation("Authorization", Token);
            request.Headers.UserAgent.ParseAdd(UserAgent);
            request.Headers.Referrer = new Uri("https://discord.com/users/@me");
            return await ExecuteAsync(request);
        }

        public async Task<RequestAnswer> GetServersList()
        {
            var request = BuildRequest(HttpMethod.Get, $"{ApiBase}/users/@me/guilds", "@me/guilds");
            return await ExecuteAsync(request);
        }

        public async Task<RequestAnswer> GetChannelsList(string ServerID)
        {
            var request = BuildRequest(HttpMethod.Get, $"{ApiBase}/guilds/{ServerID}/channels", ServerID);
            return await ExecuteAsync(request);
        }

        public async Task<RequestAnswer> GetMessages(string ServerID, string ChannelID, string Limit = "100")
        {
            var request = BuildRequest(HttpMethod.Get, $"{ApiBase}/channels/{ChannelID}/messages?limit={Limit}", $"{ServerID}/{ChannelID}");
            return await ExecuteAsync(request);
        }

        public async Task<RequestAnswer> GetLastMessageID(string ServerID, string ChannelID)
        {
            RequestAnswer answer = await GetMessages(ServerID, ChannelID);
            if (answer.StatusCode < 300)
            {
                dynamic messages = JsonConvert.DeserializeObject(answer.Answer);
                foreach (var message in messages)
                {
                    if (message.author.id == userID)
                    {
                        answer.Answer = (string)message.id;
                        break;
                    }
                }
            }
            return answer;
        }

        public async Task<int> SendMessage(string ServerID, string ChannelID, string message)
        {
            var request = BuildRequest(HttpMethod.Post, $"{ApiBase}/channels/{ChannelID}/messages", $"{ServerID}/{ChannelID}");
            string data = JsonConvert.SerializeObject(new MessageModel { content = message });
            request.Content = new StringContent(data, Encoding.UTF8, "application/json");
            RequestAnswer answer = await ExecuteAsync(request);
            return answer.StatusCode;
        }

        public async Task<int> SendMessageWithFiles(string ServerID, string ChannelID, string message, List<string> filePaths)
        {
            var request = BuildRequest(HttpMethod.Post, $"{ApiBase}/channels/{ChannelID}/messages", $"{ServerID}/{ChannelID}");
            var content = new MultipartFormDataContent();
            content.Add(new StringContent(message), "content");
            for (int i = 0; i < filePaths.Count; i++)
            {
                byte[] bytes = await File.ReadAllBytesAsync(filePaths[i]);
                var fileContent = new ByteArrayContent(bytes);
                fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
                content.Add(fileContent, $"file{i}", Path.GetFileName(filePaths[i]));
            }
            request.Content = content;
            RequestAnswer answer = await ExecuteAsync(request);
            return answer.StatusCode;
        }

        public async Task<int> DeleteMessage(string ServerID, string ChannelID, string messageID)
        {
            var request = BuildRequest(HttpMethod.Delete, $"{ApiBase}/channels/{ChannelID}/messages/{messageID}", $"{ServerID}/{ChannelID}");
            RequestAnswer answer = await ExecuteAsync(request);
            return answer.StatusCode;
        }

        public async Task<RequestAnswer> LoadServers()
        {
            isServerLoading = true;
            RequestAnswer answer = new RequestAnswer();
            while (answer.StatusCode == 429 || answer.StatusCode == 0)
            {
                answer = await GetServersList();
                await Task.Delay(250);
            }
            if (answer.StatusCode < 300)
            {
                dynamic servers = JsonConvert.DeserializeObject(answer.Answer);
                foreach (var server in servers)
                {
                    Server existingServer = Servers.FirstOrDefault(s => s.ID == (string)server.id);
                    if (existingServer != null)
                    {
                        existingServer.Name = server.name;
                        existingServer.Icon = server.icon;
                    }
                    else
                    {
                        Servers.Add(new Server { ID = server.id, Name = server.name, Icon = server.icon });
                    }
                }
            }
            LastUpdate = DateTime.Now;
            isServerLoading = false;
            return answer;
        }

        public async Task<int> LoadChannels(int Server)
        {
            isChannelsLoading = true;
            string jsonchannels = "";
            RequestAnswer answer = new RequestAnswer();
            while (jsonchannels == "" || answer.StatusCode == 429)
            {
                answer = await GetChannelsList(Servers[Server].ID);
                jsonchannels = answer.Answer;
                await Task.Delay(250);
            }
            if (answer.StatusCode < 300)
            {
                dynamic channels = JsonConvert.DeserializeObject(jsonchannels);
                List<Category> categories = new List<Category>();
                List<Channel> channelswithoutcategory = new List<Channel>();

                foreach (var channel in channels)
                {
                    if (channel.type == 4)
                    {
                        List<Channel> channelslist = new List<Channel>();
                        foreach (var inner in channels)
                        {
                            if (inner.type == 0 && inner.parent_id == channel.id)
                            {
                                channelslist.Add(new Channel { ID = inner.id, Name = inner.name });
                            }
                        }
                        categories.Add(new Category { ID = channel.id, Name = channel.name, Channels = channelslist });
                    }
                    else if (channel.parent_id == null)
                    {
                        channelswithoutcategory.Add(new Channel { ID = channel.id, Name = channel.name });
                    }
                }

                categories.Insert(0, new Category { ID = "None", Name = Strings.Get("without_category"), Channels = channelswithoutcategory });

                List<Category> oldCategories = Servers[Server].Categories ?? new List<Category>();
                foreach (var newCategory in categories)
                {
                    Category oldCategory = oldCategories.FirstOrDefault(c => c.ID == newCategory.ID);
                    if (oldCategory != null)
                    {
                        oldCategory.Name = newCategory.Name;
                        oldCategory.Channels = newCategory.Channels;
                    }
                    else
                    {
                        oldCategories.Add(newCategory);
                    }
                }
                Servers[Server].Categories = oldCategories;
            }
            Servers[Server].LastUpdate = DateTime.Now;
            isChannelsLoading = false;
            return answer.StatusCode;
        }

        public string GetErrorText(int StatusCode, int repeatCount = 0)
        {
            if (StatusCode > 199 && StatusCode < 300)
            {
                return StatusCode == 204
                    ? Strings.Get("prev_message_deleted")
                    : $"[№{repeatCount}] {Strings.Get("message_send")}";
            }
            switch (StatusCode)
            {
                case 400: return Strings.Get("error400");
                case 401: return Strings.Get("error401");
                case 403: return Strings.Get("error403");
                case 404: return Strings.Get("error404");
                case 429: return Strings.Get("error429");
                case 500: return Strings.Get("error500");
                case 499: return Strings.Get("error499");
                default: return $"{Strings.Get("error")} {StatusCode}. {Strings.Get("text_to_support")}";
            }
        }
    }
}
