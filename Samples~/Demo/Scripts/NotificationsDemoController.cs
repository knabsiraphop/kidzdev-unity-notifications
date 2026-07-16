using System;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;

namespace KidzDev.Unity.Notifications.Demo
{
    public sealed class NotificationsDemoController : MonoBehaviour
    {
        [SerializeField] TMP_Text _statusLabel;

        static readonly NotificationId OneShotId = new NotificationId("demo-one-shot");
        static readonly NotificationId DailyId = new NotificationId("demo-daily");

        void Start()
        {
            SetStatus("Ready. Press Initialize first.");
        }

        public void OnInitialize()
        {
            Notifications.Initialize(new NotificationsConfig
            {
                Channels = new[] { new NotificationChannel("demo", "Demo", "Notifications Demo channel") },
                DefaultChannelId = "demo",
            });
            SetStatus("Initialized.");
        }

        public async void OnRequestPermission()
        {
            var permission = await Notifications.RequestPermissionAsync(destroyCancellationToken);
            SetStatus($"Permission: {permission}");
        }

        public void OnScheduleOneShot()
        {
            var result = Notifications.Schedule(new NotificationRequest(
                OneShotId, "Demo reminder", "One-shot notification, fires 10s after scheduling.",
                NotificationTrigger.AfterDelay(TimeSpan.FromSeconds(10)), "demo"));
            SetStatus($"Schedule one-shot: {result.Outcome}");
        }

        public void OnScheduleDaily()
        {
            var result = Notifications.Schedule(new NotificationRequest(
                DailyId, "Daily demo", "Repeating daily notification.",
                NotificationTrigger.DailyAt(9, 0), "demo"));
            SetStatus($"Schedule daily: {result.Outcome}");
        }

        public void OnCancelAll()
        {
            Notifications.CancelAll();
            SetStatus("Cancelled all.");
        }

        public async void OnCheckLaunchNotification()
        {
            var launch = await Notifications.GetLaunchNotificationAsync(destroyCancellationToken);
            SetStatus(launch.HasValue ? $"Launch notification: {launch.Value.Key}" : "No launch notification.");
        }

        void SetStatus(string message)
        {
            Debug.Log($"[NotificationsDemo] {message}");
            if (_statusLabel) _statusLabel.text = message;
        }
    }
}
