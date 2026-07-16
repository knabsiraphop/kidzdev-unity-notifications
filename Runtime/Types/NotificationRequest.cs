namespace KidzDev.Unity.Notifications
{
    public readonly struct NotificationRequest
    {
        public NotificationId Id { get; }
        public string Title { get; }
        public string Body { get; }
        public NotificationTrigger Trigger { get; }
        public string ChannelId { get; }
        public string Data { get; }        // free-form deep-link payload, round-trips via launch inspection
        public int? Badge { get; }         // iOS Badge / Android Number; null = untouched

        // Android only. Id registered in Project Settings > Mobile Notifications > Notification
        // Icons (or a drawable name / content URI). Null/empty falls back to
        // NotificationsConfig.DefaultSmallIcon, then the plugin's default icon.
        // iOS has no per-notification icon at the OS level — it always renders the app icon —
        // so this field is ignored there.
        public string SmallIcon { get; }

        // Android only, same resolution rule as SmallIcon. Renders to the left of the content
        // view, with the small icon badged on top of it. Ignored on iOS for the same reason.
        public string LargeIcon { get; }

        public NotificationRequest(
            NotificationId id,
            string title,
            string body,
            NotificationTrigger trigger,
            string channelId,
            string data = null,
            int? badge = null,
            string smallIcon = null,
            string largeIcon = null)
        {
            Id = id;
            Title = title;
            Body = body;
            Trigger = trigger;
            ChannelId = channelId;
            Data = data;
            Badge = badge;
            SmallIcon = smallIcon;
            LargeIcon = largeIcon;
        }
    }
}
