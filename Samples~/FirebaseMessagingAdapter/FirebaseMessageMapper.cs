using System;
using Firebase.Messaging;

namespace KidzDev.Unity.Notifications.Samples
{
    /// <summary>
    /// Maps a foreground <c>FirebaseMessage</c> to a <see cref="NotificationRequest"/>. Kept
    /// separate from <see cref="FirebaseMessagingBootstrap"/> so the payload convention is easy to
    /// review/adjust without touching the event-wiring code. See the sample README for the exact
    /// data-key convention this expects your server to send.
    /// </summary>
    public static class FirebaseMessageMapper
    {
        public const string TitleKey = "title";
        public const string BodyKey = "body";
        public const string ChannelIdKey = "channel_id";
        public const string NotificationKeyKey = "notification_key";
        public const string DataKey = "data"; // free-form deep-link payload, forwarded to NotificationRequest.Data verbatim

        /// <summary>
        /// Returns null if the message has neither a Notification block nor a "title" data key —
        /// nothing sensible to show. ChannelId is left null when the "channel_id" data key is
        /// absent; NotificationService falls back to NotificationsConfig.DefaultChannelId for you.
        /// </summary>
        public static NotificationRequest? ToRequest(FirebaseMessage message)
        {
            var title = message.Notification?.Title;
            var body = message.Notification?.Body;

            if (message.Data != null)
            {
                if (string.IsNullOrEmpty(title) && message.Data.TryGetValue(TitleKey, out var dataTitle))
                    title = dataTitle;
                if (string.IsNullOrEmpty(body) && message.Data.TryGetValue(BodyKey, out var dataBody))
                    body = dataBody;
            }

            if (string.IsNullOrEmpty(title))
                return null;

            string channelId = null;
            string key = message.MessageId;
            string data = null;

            if (message.Data != null)
            {
                if (message.Data.TryGetValue(ChannelIdKey, out var explicitChannel))
                    channelId = explicitChannel;
                if (message.Data.TryGetValue(NotificationKeyKey, out var explicitKey) && !string.IsNullOrEmpty(explicitKey))
                    key = explicitKey;
                if (message.Data.TryGetValue(DataKey, out var explicitData))
                    data = explicitData;
            }

            if (string.IsNullOrEmpty(key))
                key = Guid.NewGuid().ToString("N"); // MessageId can be absent on some payload shapes; still needs a valid NotificationId

            return new NotificationRequest(
                new NotificationId(key),
                title,
                body ?? string.Empty,
                NotificationTrigger.AfterDelay(TimeSpan.Zero), // "show now" — this only ever runs for a message received while already in the foreground
                channelId,
                data);
        }
    }
}
