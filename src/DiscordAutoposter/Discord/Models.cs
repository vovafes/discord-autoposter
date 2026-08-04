using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace DiscordAutoposter.Discord
{
    public class Server
    {
        public Server()
        {
            Categories = new List<Category>();
            LastUpdate = DateTime.MinValue;
        }
        public string ID { get; set; }
        public string Name { get; set; }
        public string Icon { get; set; }
        public List<Category> Categories { get; set; }
        public DateTime LastUpdate { get; set; }
    }

    public class Category
    {
        public Category()
        {
            Channels = new List<Channel>();
        }
        public string ID { get; set; }
        public string Name { get; set; }
        public List<Channel> Channels { get; set; }
    }

    public class Channel
    {
        public string ID { get; set; }
        public string Name { get; set; }
    }

    public class DiscordMessage
    {
        public string ID { get; set; }
        public string Content { get; set; }
        public string Author { get; set; }
        public string AuthorID { get; set; }
        public string Timestamp { get; set; }
        public string ServerID { get; set; }
        public string ChannelID { get; set; }
    }

    public class DiscordUser
    {
        public string UserId { get; set; }
        public string Username { get; set; }
        public string Discriminator { get; set; }
        public string Avatar { get; set; }

        public DiscordUser(string json)
        {
            var data = JsonConvert.DeserializeObject<dynamic>(json);
            Username = data.username;
            Discriminator = data.discriminator;
            UserId = data.id;
            Avatar = data.avatar;
        }
    }

    public class MessageModel
    {
        public string content { get; set; }
    }

    public class RequestAnswer
    {
        public RequestAnswer()
        {
            Answer = "";
            StatusCode = 0;
        }
        public string Answer { get; set; }
        public int StatusCode { get; set; }
    }
}
