namespace KidzDev.Unity.Notifications
{
    public sealed class NotificationsConfig
    {
        public NotificationChannel[] Channels { get; set; }
        public string DefaultChannelId { get; set; }   // used when NotificationRequest.ChannelId is null/empty

        // Android only — used when the request's own SmallIcon/LargeIcon is null/empty. Null here
        // too means "let the plugin fall back to its own default icon." See NotificationRequest
        // for the registration rule and why iOS has no equivalent.
        public string DefaultSmallIcon { get; set; }
        public string DefaultLargeIcon { get; set; }

        // Auto-clears the delivered tray on every app foreground — avoids stale "come back!"
        // notifications sitting around while the player is already in the game.
        public bool ClearDeliveredOnAppFocus { get; set; } = true;
    }
}
