using System.Threading;
using Cysharp.Threading.Tasks;

namespace KidzDev.Unity.Notifications
{
    // Static facade over NotificationService.Default — house style (see AudioSystem, Analytics).
    public static class Notifications
    {
        private static NotificationService _default;

        public static NotificationService Default => _default ??= new NotificationService(NotificationSchedulerFactory.CreateForCurrentPlatform());

        public static bool IsInitialized => Default.IsInitialized;
        public static void Initialize(NotificationsConfig config) => Default.Initialize(config);

        public static NotificationPermission CurrentPermission => Default.CurrentPermission;
        public static UniTask<NotificationPermission> RequestPermissionAsync(CancellationToken ct = default) => Default.RequestPermissionAsync(ct);

        public static ScheduleResult Schedule(NotificationRequest request) => Default.Schedule(request);
        public static bool IsScheduled(NotificationId id) => Default.IsScheduled(id);
        public static void Cancel(NotificationId id) => Default.Cancel(id);
        public static void CancelAll() => Default.CancelAll();
        public static void ClearDelivered() => Default.ClearDelivered();
        public static void SetBadge(int count) => Default.SetBadge(count);
        public static UniTask<LaunchNotification?> GetLaunchNotificationAsync(CancellationToken ct = default) => Default.GetLaunchNotificationAsync(ct);
    }
}
