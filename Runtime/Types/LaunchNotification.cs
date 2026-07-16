namespace KidzDev.Unity.Notifications
{
    // Payload of the notification that opened the app, for deep-link routing. No myworld
    // equivalent existed for this.
    public readonly struct LaunchNotification
    {
        public string Key { get; }
        public string ChannelId { get; }
        public string Data { get; }
        public string Title { get; }
        public string Body { get; }

        public LaunchNotification(string key, string channelId, string data, string title, string body)
        {
            Key = key;
            ChannelId = channelId;
            Data = data;
            Title = title;
            Body = body;
        }

        public bool Matches(NotificationId id) => Key == id.Key;
    }
}
