#if UNITY_ANDROID
using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Unity.Notifications.Android;

namespace KidzDev.Unity.Notifications
{
    internal sealed class AndroidNotificationScheduler : INotificationScheduler
    {
        public bool IsSupported => true;

        public NotificationPermission CurrentPermission => Map(AndroidNotificationCenter.UserPermissionToPost);

        public async UniTask<NotificationPermission> RequestPermissionAsync(CancellationToken ct)
        {
            var request = new PermissionRequest();
            // Await ANY terminal state, never a specific one — awaiting only Allowed is what made
            // the myworld reference hang forever on Deny.
            while (request.Status == PermissionStatus.RequestPending)
            {
                if (ct.IsCancellationRequested)
                    return NotificationPermission.NotDetermined;
                await UniTask.Yield(PlayerLoopTiming.Update, ct);
            }
            return Map(request.Status);
        }

        public void RegisterChannels(IReadOnlyList<NotificationChannel> channels)
        {
            AndroidNotificationCenter.Initialize();
            for (var i = 0; i < channels.Count; i++)
            {
                var channel = channels[i];
                AndroidNotificationCenter.RegisterNotificationChannel(new AndroidNotificationChannel(
                    channel.Id, channel.Name, channel.Description, MapImportance(channel.Importance)));
            }
        }

        public void Schedule(NotificationRequest request)
        {
            var now = DateTime.Now;
            var notification = new AndroidNotification
            {
                Title = request.Title,
                Text = request.Body,
                FireTime = TriggerResolver.ResolveFireTime(request.Trigger, now),
                ShowInForeground = false,
                IntentData = NotificationEnvelopeCodec.Encode(request.Id.Key, request.Data),
            };

            var repeatInterval = TriggerResolver.ResolveRepeatInterval(request.Trigger);
            if (repeatInterval.HasValue)
                notification.RepeatInterval = repeatInterval;

            if (request.Badge.HasValue)
                notification.Number = request.Badge.Value;

            if (!string.IsNullOrEmpty(request.SmallIcon))
                notification.SmallIcon = request.SmallIcon;
            if (!string.IsNullOrEmpty(request.LargeIcon))
                notification.LargeIcon = request.LargeIcon;

            AndroidNotificationCenter.SendNotificationWithExplicitID(notification, request.ChannelId, request.Id.AndroidId);
        }

        public bool IsScheduled(NotificationId id)
        {
            var status = AndroidNotificationCenter.CheckScheduledNotificationStatus(id.AndroidId);
            return status == NotificationStatus.Scheduled || status == NotificationStatus.Delivered;
        }

        public void Cancel(NotificationId id) => AndroidNotificationCenter.CancelNotification(id.AndroidId); // scheduled AND delivered

        public void CancelAll() => AndroidNotificationCenter.CancelAllNotifications();

        public void ClearDelivered() => AndroidNotificationCenter.CancelAllDisplayedNotifications();

        public void SetBadge(int count)
        {
            // iOS-only concept in this package's contract; Android badge count rides per-notification (AndroidNotification.Number).
        }

        public async UniTask<LaunchNotification?> GetLaunchNotificationAsync(CancellationToken ct)
        {
            await UniTask.Yield(PlayerLoopTiming.Update, ct); // keep call shape async-consistent with the iOS impl
            var intent = AndroidNotificationCenter.GetLastNotificationIntent();
            if (intent == null)
                return null;
            if (!NotificationEnvelopeCodec.TryDecode(intent.Notification.IntentData, out var key, out var data))
                return null;

            return new LaunchNotification(key, intent.Channel, data, intent.Notification.Title, intent.Notification.Text);
        }

        private static Importance MapImportance(NotificationChannelImportance importance)
        {
            switch (importance)
            {
                case NotificationChannelImportance.Low: return Importance.Low;
                case NotificationChannelImportance.High: return Importance.High;
                default: return Importance.Default;
            }
        }

        private static NotificationPermission Map(PermissionStatus status)
        {
            switch (status)
            {
                case PermissionStatus.Allowed:
                    return NotificationPermission.Granted;
                case PermissionStatus.Denied:
                    return NotificationPermission.Denied;
                case PermissionStatus.DeniedDontAskAgain:
                case PermissionStatus.NotificationsBlockedForApp:
                    return NotificationPermission.DeniedDontAskAgain;
                default:
                    return NotificationPermission.NotDetermined;
            }
        }
    }
}
#endif
