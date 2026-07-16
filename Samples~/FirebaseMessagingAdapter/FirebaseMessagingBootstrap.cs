using System;
using System.Threading.Tasks;
using Firebase;
using Firebase.Messaging;
using UnityEngine;

namespace KidzDev.Unity.Notifications.Samples
{
    /// <summary>
    /// Awaits Firebase's dependency check, then wires <c>FirebaseMessaging.TokenReceived</c> and
    /// <c>FirebaseMessaging.MessageReceived</c>. Requires the Firebase Messaging Unity SDK
    /// installed separately (a different package from Firebase Analytics) — see the sample
    /// README's setup section. Not compiled until this sample is imported and the SDK is present.
    ///
    /// Scope: local-notification routing only handles messages received while the app is in the
    /// FOREGROUND — that is the one case Firebase does not display automatically, so it's routed
    /// into this package's own Notifications.Schedule(...) to make it visible. Background/killed-app
    /// delivery of "notification"-type messages already happens automatically via the OS/Firebase's
    /// own service, with no code required. Background/killed-app delivery of DATA-ONLY messages is
    /// NOT handled here — that requires a native Android background service, which is out of scope
    /// for this package. See the README for the full explanation.
    ///
    /// Requires Notifications.Initialize(...) to already have been called (with a channel that
    /// matches whatever "channel_id" your server sends, or a DefaultChannelId configured) before
    /// any message can be scheduled — call this bootstrap's Start after that, e.g. later in the
    /// same bootstrap scene.
    /// </summary>
    public sealed class FirebaseMessagingBootstrap : MonoBehaviour
    {
        /// <summary>Fires with the current registration token — send this to your game server so it can target this device.</summary>
        public static event Action<string> OnTokenReceived;

        /// <summary>
        /// Fires for every foreground message BEFORE it's mapped to a NotificationRequest, with the
        /// raw FirebaseMessage — use this for silent data-sync reactions, your own analytics, or
        /// reading fields (RawData, Priority, CollapseKey, ...) this package doesn't otherwise
        /// surface. A throwing handler here is caught and logged; it cannot break local-notification
        /// routing for the same message.
        /// </summary>
        public static event Action<FirebaseMessage> OnMessageReceived;

        private static TaskCompletionSource<bool> s_ready = NewReadyTcs();
        private static bool s_bootstrapPresent;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            // Static fields/events survive across scene loads whenever domain reload is disabled
            // (Enter Play Mode Options) — without this, a second Play Mode session would reuse a
            // TaskCompletionSource already resolved by the first, and stale OnTokenReceived/
            // OnMessageReceived subscribers from destroyed objects would still fire.
            s_ready = NewReadyTcs();
            s_bootstrapPresent = false;
            OnTokenReceived = null;
            OnMessageReceived = null;
        }

        private static TaskCompletionSource<bool> NewReadyTcs() => new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

        private void Awake() => s_bootstrapPresent = true;

        private async void Start()
        {
            DependencyStatus status;
            try
            {
                status = await FirebaseApp.CheckAndFixDependenciesAsync();
            }
            catch (Exception ex)
            {
                Debug.LogError($"[Notifications] Firebase dependency check threw ({ex.GetType().Name}: {ex.Message}); messaging not initialized.");
                s_ready.TrySetResult(false);
                return;
            }

            if (status != DependencyStatus.Available)
            {
                Debug.LogError($"[Notifications] Firebase dependencies unavailable ({status}); messaging not initialized.");
                s_ready.TrySetResult(false);
                return;
            }

            FirebaseMessaging.TokenReceived += HandleTokenReceived;
            FirebaseMessaging.MessageReceived += HandleMessageReceived;
            s_ready.TrySetResult(true);

            try
            {
                await FirebaseMessaging.RequestPermissionAsync();
            }
            catch (Exception ex)
            {
                // Same OS permission this package's own Notifications.RequestPermissionAsync() requests —
                // a failure here doesn't block local scheduling, just push registration.
                Debug.LogError($"[Notifications] FirebaseMessaging.RequestPermissionAsync threw: {ex.Message}");
            }
        }

        private void OnDestroy()
        {
            FirebaseMessaging.TokenReceived -= HandleTokenReceived;
            FirebaseMessaging.MessageReceived -= HandleMessageReceived;
        }

        /// <summary>
        /// Subscribes this device to a topic — pushes sent to the topic reach every subscriber
        /// without per-token server-side fan-out. Subscriptions persist server-side per app
        /// instance and survive token rotation automatically; nothing to persist locally.
        /// </summary>
        public static async Task<bool> SubscribeToTopicAsync(string topic)
        {
            if (string.IsNullOrWhiteSpace(topic))
            {
                Debug.LogError("[Notifications] SubscribeToTopicAsync: topic must not be null/empty.");
                return false;
            }
            if (!s_bootstrapPresent)
            {
                Debug.LogError("[Notifications] SubscribeToTopicAsync: add FirebaseMessagingBootstrap to the scene before subscribing to topics.");
                return false;
            }
            if (!await s_ready.Task)
            {
                Debug.LogError("[Notifications] SubscribeToTopicAsync: Firebase Messaging failed to initialize; see the earlier error.");
                return false;
            }

            try
            {
                await FirebaseMessaging.SubscribeAsync(topic);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[Notifications] SubscribeToTopicAsync('{topic}') threw: {ex.Message}");
                return false;
            }
        }

        /// <summary>Unsubscribes this device from a topic. See <see cref="SubscribeToTopicAsync"/>.</summary>
        public static async Task<bool> UnsubscribeFromTopicAsync(string topic)
        {
            if (string.IsNullOrWhiteSpace(topic))
            {
                Debug.LogError("[Notifications] UnsubscribeFromTopicAsync: topic must not be null/empty.");
                return false;
            }
            if (!s_bootstrapPresent)
            {
                Debug.LogError("[Notifications] UnsubscribeFromTopicAsync: add FirebaseMessagingBootstrap to the scene before unsubscribing from topics.");
                return false;
            }
            if (!await s_ready.Task)
            {
                Debug.LogError("[Notifications] UnsubscribeFromTopicAsync: Firebase Messaging failed to initialize; see the earlier error.");
                return false;
            }

            try
            {
                await FirebaseMessaging.UnsubscribeAsync(topic);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[Notifications] UnsubscribeFromTopicAsync('{topic}') threw: {ex.Message}");
                return false;
            }
        }

        private static void HandleTokenReceived(object sender, TokenReceivedEventArgs args) => OnTokenReceived?.Invoke(args.Token);

        private static void HandleMessageReceived(object sender, MessageReceivedEventArgs e)
        {
            try
            {
                OnMessageReceived?.Invoke(e.Message);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[Notifications] OnMessageReceived subscriber threw: {ex.Message}");
            }

            NotificationRequest? request;
            try
            {
                request = FirebaseMessageMapper.ToRequest(e.Message);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[Notifications] Failed to map FCM message to a NotificationRequest: {ex.Message}");
                return;
            }

            if (!request.HasValue)
                return; // no title in either the Notification block or the "title" data key — nothing to show

            if (!Notifications.IsInitialized)
            {
                Debug.LogError("[Notifications] Received an FCM message before Notifications.Initialize(...) was called — dropped it. Call Initialize earlier in your bootstrap sequence.");
                return;
            }

            var result = Notifications.Schedule(request.Value);
            if (!result.Success)
                Debug.LogWarning($"[Notifications] FCM message did not schedule: {result.Outcome}" + (result.Error != null ? $" ({result.Error})" : ""));
        }
    }
}
