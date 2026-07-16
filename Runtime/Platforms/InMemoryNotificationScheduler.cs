using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace KidzDev.Unity.Notifications
{
    // Simulating fake, not a hole — Editor, non-mobile players, and EditMode tests all share this
    // class, so idempotency / IsScheduled behave identically to a real device without touching any
    // platform API. Unguarded (no #if) so it also serves as the InMemory arm of the factory.
    internal sealed class InMemoryNotificationScheduler : INotificationScheduler
    {
        private readonly Dictionary<string, NotificationRequest> scheduled = new Dictionary<string, NotificationRequest>();

        public bool IsSupported => true;

        // Test/Editor-configurable — real platform impls derive this from the OS.
        public NotificationPermission CurrentPermission { get; set; } = NotificationPermission.Granted;
        public LaunchNotification? SimulatedLaunchNotification { get; set; }

        public UniTask<NotificationPermission> RequestPermissionAsync(CancellationToken ct) => UniTask.FromResult(CurrentPermission);

        public void RegisterChannels(IReadOnlyList<NotificationChannel> channels)
        {
            // Nothing to register — channel existence is validated by NotificationService itself.
        }

        public void Schedule(NotificationRequest request)
        {
            Debug.Log($"[Notifications] (simulated) scheduled '{request.Id.Key}' on channel '{request.ChannelId}': \"{request.Title}\" / \"{request.Body}\"");
            scheduled[request.Id.Key] = request;
        }

        public bool IsScheduled(NotificationId id) => scheduled.ContainsKey(id.Key);

        // Test-only inspection of what NotificationService actually resolved and handed down
        // (channel/icon fallbacks, envelope-free — this fake doesn't apply the envelope).
        internal bool TryGetScheduled(NotificationId id, out NotificationRequest request) => scheduled.TryGetValue(id.Key, out request);

        public void Cancel(NotificationId id) => scheduled.Remove(id.Key);

        public void CancelAll() => scheduled.Clear();

        public void ClearDelivered()
        {
            // No tray to simulate.
        }

        public void SetBadge(int count)
        {
            // No-op — matches the Android contract (iOS-only feature).
        }

        public UniTask<LaunchNotification?> GetLaunchNotificationAsync(CancellationToken ct) => UniTask.FromResult(SimulatedLaunchNotification);
    }
}
