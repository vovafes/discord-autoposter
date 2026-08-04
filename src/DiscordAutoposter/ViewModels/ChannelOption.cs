namespace DiscordAutoposter.ViewModels
{
    // Flattened "Category / Channel" entry used to populate the channel
    // picker combo box once a server's channel list has been loaded.
    public class ChannelOption
    {
        public string ServerId { get; set; }
        public string ServerName { get; set; }
        public string ChannelId { get; set; }
        public string ChannelName { get; set; }
        public string CategoryName { get; set; }

        public string DisplayName => string.IsNullOrEmpty(CategoryName) || CategoryName == "Without category"
            ? "#" + ChannelName
            : $"{CategoryName} / #{ChannelName}";

        public override string ToString() => DisplayName;
    }
}
