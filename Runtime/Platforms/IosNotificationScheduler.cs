#if UNITY_IOS
using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Unity.Notifications.iOS;

namespace KidzDev.Unity.Notifications
{
    internal sealed class IosNotificationScheduler : INotificationScheduler
    {
        public bool IsSupported => true;

        public NotificationPermission CurrentPermission => Map(iOSNotificationCenter.GetNotificationSettings().AuthorizationStatus);

        public async UniTask<NotificationPermission> RequestPermissionAsync(CancellationToken ct)
        {
            // registerForRemoteNotifications: false — push is out of scope for this package.
            using var request = new AuthorizationRequest(
                AuthorizationOption.Alert | AuthorizationOption.Badge | AuthorizationOption.Sound,
                registerForRemoteNotifications: false);

            while (!request.IsFinished)
            {
                if (ct.IsCancellationRequested)
                    return NotificationPermission.NotDetermined;
                await UniTask.Yield(PlayerLoopTiming.Update, ct);
            }
            return request.Granted ? NotificationPermission.Granted : NotificationPermission.Denied;
        }

        public void RegisterChannels(IReadOnlyList<NotificationChannel> channels)
        {
            // No channel-registration step on iOS — channel ids are validated by NotificationService
            // and used only as ThreadIdentifier (Notification Center grouping) per request.
        }

        public void Schedule(NotificationRequest request)
        {
            // SmallIcon/LargeIcon are Android-only in this package's contract; iOS always renders
            // the app icon and exposes no per-notification icon API.
            var notification = new iOSNotification
            {
                Identifier = request.Id.IosIdentifier,
                Title = request.Title,
                Body = request.Body,
                ShowInForeground = false,
                CategoryIdentifier = string.Empty,
                ThreadIdentifier = request.ChannelId,
                Data = NotificationEnvelopeCodec.Encode(request.Id.Key, request.Data),
                Trigger = BuildTrigger(request.Trigger),
            };

            if (request.Badge.HasValue)
                notification.Badge = request.Badge.Value;

            iOSNotificationCenter.ScheduleNotification(notification);
        }

        public bool IsScheduled(NotificationId id)
        {
            var scheduled = iOSNotificationCenter.GetScheduledNotifications();
            for (var i = 0; i < scheduled.Length; i++)
            {
                if (scheduled[i].Identifier == id.IosIdentifier)
                    return true;
            }
            return false;
        }

        public void Cancel(NotificationId id)
        {
            iOSNotificationCenter.RemoveScheduledNotification(id.IosIdentifier);
            iOSNotificationCenter.RemoveDeliveredNotification(id.IosIdentifier);
        }

        public void CancelAll()
        {
            iOSNotificationCenter.RemoveAllScheduledNotifications();
            iOSNotificationCenter.RemoveAllDeliveredNotifications();
        }

        public void ClearDelivered() => iOSNotificationCenter.RemoveAllDeliveredNotifications();

        public void SetBadge(int count) => iOSNotificationCenter.ApplicationBadge = count;

        public async UniTask<LaunchNotification?> GetLaunchNotificationAsync(CancellationToken ct)
        {
            var op = iOSNotificationCenter.QueryLastRespondedNotification();
            while (op.State == QueryLastRespondedNotificationState.Pending)
            {
                if (ct.IsCancellationRequested)
                    return null;
                await UniTask.Yield(PlayerLoopTiming.Update, ct);
            }

            if (op.State != QueryLastRespondedNotificationState.HaveRespondedNotification)
                return null;

            var notification = op.Notification;
            if (!NotificationEnvelopeCodec.TryDecode(notification.Data, out var key, out var data))
                return null;

            return new LaunchNotification(key, notification.ThreadIdentifier, data, notification.Title, notification.Body);
        }

        private static iOSNotificationTrigger BuildTrigger(NotificationTrigger trigger)
        {
            switch (trigger.Kind)
            {
                case NotificationTrigger.TriggerKind.AfterDelay:
                    return new iOSNotificationTimeIntervalTrigger { TimeInterval = trigger.Delay, Repeats = false };
                case NotificationTrigger.TriggerKind.EveryInterval:
                    return new iOSNotificationTimeIntervalTrigger { TimeInterval = trigger.Delay, Repeats = true };
                case NotificationTrigger.TriggerKind.At:
                    return new iOSNotificationCalendarTrigger
                    {
                        Year = trigger.AtTime.Year,
                        Month = trigger.AtTime.Month,
                        Day = trigger.AtTime.Day,
                        Hour = trigger.AtTime.Hour,
                        Minute = trigger.AtTime.Minute,
                        Second = trigger.AtTime.Second,
                        Repeats = false,
                    };
                case NotificationTrigger.TriggerKind.DailyAt:
                    return new iOSNotificationCalendarTrigger
                    {
                        Hour = trigger.Hour,
                        Minute = trigger.Minute,
                        Second = 0,
                        Repeats = true,
                    };
                default:
                    throw new ArgumentOutOfRangeException(nameof(trigger));
            }
        }

        private static NotificationPermission Map(AuthorizationStatus status)
        {
            switch (status)
            {
                case AuthorizationStatus.Authorized:
                case AuthorizationStatus.Provisional:
                case AuthorizationStatus.Ephemeral:
                    return NotificationPermission.Granted;
                case AuthorizationStatus.Denied:
                    return NotificationPermission.Denied;
                default:
                    return NotificationPermission.NotDetermined;
            }
        }
    }
}
#endif
