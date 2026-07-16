using System;
using UnityEngine;

namespace KidzDev.Unity.Notifications
{
    // Optional authoring convenience — NotificationsConfig (the plain class) stays the engine of
    // truth so code-first consumers are unaffected. NotificationChannel is a get-only readonly
    // struct and can't be serialized directly, hence the mirrored ChannelDefinition below.
    [CreateAssetMenu(menuName = "KidzDev/Notifications/Config", fileName = "NotificationsConfig")]
    public sealed class NotificationsConfigAsset : ScriptableObject
    {
        [Serializable]
        public sealed class ChannelDefinition
        {
            public string id;
            public string name;
            [TextArea] public string description;
            public NotificationChannelImportance importance = NotificationChannelImportance.Default;
        }

        [Tooltip("At least one channel is required.")]
        public ChannelDefinition[] channels;

        [Tooltip("Used when a NotificationRequest.ChannelId is null/empty. Must match one of the channel ids above.")]
        public string defaultChannelId;

        [Tooltip("Android only. Id registered in Project Settings > Mobile Notifications > Notification Icons, or a drawable name/URI. Used when a request's own SmallIcon is empty. iOS has no per-notification icon API and ignores this.")]
        public string defaultSmallIcon;

        [Tooltip("Android only, same resolution rule as Default Small Icon.")]
        public string defaultLargeIcon;

        [Tooltip("Auto-clears the delivered notification tray on every app foreground.")]
        public bool clearDeliveredOnAppFocus = true;

        public NotificationsConfig ToConfig()
        {
            var mapped = channels == null ? Array.Empty<NotificationChannel>() : new NotificationChannel[channels.Length];
            for (var i = 0; i < mapped.Length; i++)
            {
                var c = channels[i];
                mapped[i] = new NotificationChannel(c.id, c.name, c.description, c.importance);
            }

            return new NotificationsConfig
            {
                Channels = mapped,
                DefaultChannelId = defaultChannelId,
                DefaultSmallIcon = defaultSmallIcon,
                DefaultLargeIcon = defaultLargeIcon,
                ClearDeliveredOnAppFocus = clearDeliveredOnAppFocus,
            };
        }
    }
}
