using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace KidzDev.Unity.Notifications
{
    // All policy lives here, once: idempotency, permission gating, channel-id resolution.
    // INotificationScheduler stays a dumb primitive seam.
    public sealed class NotificationService : IDisposable
    {
        private readonly INotificationScheduler scheduler;
        private NotificationsConfig config;
        private bool initialized;
        private bool launchNotificationQueried;
        private LaunchNotification? cachedLaunchNotification;
        private bool focusHooked;

        public NotificationService(INotificationScheduler scheduler)
        {
            this.scheduler = scheduler ?? throw new ArgumentNullException(nameof(scheduler));
        }

        public bool IsInitialized => initialized;

        public void Initialize(NotificationsConfig config)
        {
            if (initialized)
                return;
            if (config == null)
                throw new ArgumentNullException(nameof(config));
            if (config.Channels == null || config.Channels.Length == 0)
                throw new ArgumentException("At least one NotificationChannel is required.", nameof(config));

            this.config = config;
            scheduler.RegisterChannels(config.Channels);
            initialized = true;

            if (config.ClearDeliveredOnAppFocus)
            {
                Application.focusChanged += OnApplicationFocusChanged;
                focusHooked = true;
            }
        }

        // Detaches from Application.focusChanged. Does not reset IsInitialized/config —
        // Dispose means "stop listening to engine events", not "undo initialization". The
        // Notifications.Default singleton is process-lifetime and never disposed by design;
        // this exists for anyone constructing NotificationService directly (tests, multi-instance
        // setups) so they aren't stuck with a handler outliving the instance.
        public void Dispose()
        {
            if (!focusHooked)
                return;
            Application.focusChanged -= OnApplicationFocusChanged;
            focusHooked = false;
        }

        public NotificationPermission CurrentPermission => scheduler.CurrentPermission;

        public UniTask<NotificationPermission> RequestPermissionAsync(CancellationToken ct = default)
        {
            EnsureInitialized();
            return scheduler.RequestPermissionAsync(ct);
        }

        public ScheduleResult Schedule(NotificationRequest request)
        {
            EnsureInitialized();

            var channelId = string.IsNullOrEmpty(request.ChannelId) ? config.DefaultChannelId : request.ChannelId;
            if (string.IsNullOrEmpty(channelId))
                throw new ArgumentException("NotificationRequest.ChannelId is empty and no DefaultChannelId is configured on NotificationsConfig.");
            if (!ChannelExists(channelId))
                throw new ArgumentException($"Unknown channel id '{channelId}'. Register it in NotificationsConfig.Channels first.");

            if (!scheduler.IsSupported)
                return ScheduleResult.NotSupported();
            if (scheduler.CurrentPermission != NotificationPermission.Granted)
                return ScheduleResult.PermissionDenied();

            // Icon names aren't validated here — registration is a Gradle/build-time asset step
            // nothing at runtime can check; an unknown name is deliberately allowed through
            // (Android falls back to the plugin's default icon).
            var smallIcon = string.IsNullOrEmpty(request.SmallIcon) ? config.DefaultSmallIcon : request.SmallIcon;
            var largeIcon = string.IsNullOrEmpty(request.LargeIcon) ? config.DefaultLargeIcon : request.LargeIcon;

            var resolved = new NotificationRequest(
                request.Id, request.Title, request.Body, request.Trigger, channelId, request.Data, request.Badge, smallIcon, largeIcon);

            if (resolved.Trigger.IsRepeating)
            {
                // Repeating: keep whatever's already scheduled rather than resetting its cadence.
                if (scheduler.IsScheduled(resolved.Id))
                    return ScheduleResult.AlreadyScheduled();
            }
            else
            {
                // One-shot: cancel-before-reschedule so re-requesting the same id never double-fires.
                scheduler.Cancel(resolved.Id);
            }

            try
            {
                scheduler.Schedule(resolved);
                return ScheduleResult.Scheduled();
            }
            catch (Exception ex)
            {
                // Every expected failure (NotSupported, PermissionDenied, AlreadyScheduled) already
                // returned above — anything reaching here is unexpected, so log it loudly rather
                // than let it disappear into an easily-ignored typed result.
                Debug.LogException(ex);
                return ScheduleResult.Failed($"{ex.GetType().Name}: {ex.Message}");
            }
        }

        public bool IsScheduled(NotificationId id)
        {
            EnsureInitialized();
            return scheduler.IsScheduled(id);
        }

        public void Cancel(NotificationId id)
        {
            EnsureInitialized();
            scheduler.Cancel(id);
        }

        public void CancelAll()
        {
            EnsureInitialized();
            scheduler.CancelAll();
        }

        public void ClearDelivered()
        {
            EnsureInitialized();
            scheduler.ClearDelivered();
        }

        public void SetBadge(int count)
        {
            EnsureInitialized();
            scheduler.SetBadge(count);
        }

        // Cached, not consume-once — deep-link routers can re-query safely.
        public async UniTask<LaunchNotification?> GetLaunchNotificationAsync(CancellationToken ct = default)
        {
            EnsureInitialized();

            if (launchNotificationQueried)
                return cachedLaunchNotification;

            cachedLaunchNotification = await scheduler.GetLaunchNotificationAsync(ct);
            launchNotificationQueried = true;
            return cachedLaunchNotification;
        }

        private void OnApplicationFocusChanged(bool hasFocus)
        {
            if (hasFocus)
                scheduler.ClearDelivered();
        }

        private bool ChannelExists(string channelId)
        {
            foreach (var channel in config.Channels)
            {
                if (channel.Id == channelId)
                    return true;
            }
            return false;
        }

        private void EnsureInitialized()
        {
            if (!initialized)
                throw new InvalidOperationException("NotificationService is not initialized. Call Initialize(NotificationsConfig) first.");
        }
    }
}
