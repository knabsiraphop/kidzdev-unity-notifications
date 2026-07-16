using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace KidzDev.Unity.Notifications
{
    // Dumb platform primitives only — no policy. NotificationService owns idempotency,
    // permission gating, and channel-id resolution.
    public interface INotificationScheduler
    {
        bool IsSupported { get; }
        NotificationPermission CurrentPermission { get; }
        UniTask<NotificationPermission> RequestPermissionAsync(CancellationToken ct);
        void RegisterChannels(IReadOnlyList<NotificationChannel> channels);
        void Schedule(NotificationRequest request);
        bool IsScheduled(NotificationId id);
        void Cancel(NotificationId id);            // scheduled AND delivered
        void CancelAll();
        void ClearDelivered();                     // tray only, scheduled untouched
        void SetBadge(int count);                  // iOS only; Android/InMemory no-op
        UniTask<LaunchNotification?> GetLaunchNotificationAsync(CancellationToken ct);
    }
}
