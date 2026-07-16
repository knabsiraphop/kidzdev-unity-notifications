using System;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using NUnit.Framework;

namespace KidzDev.Unity.Notifications.Tests
{
    sealed class NotificationServiceTests
    {
        private NotificationService _service;

        [TearDown]
        public void TearDown() => _service?.Dispose();

        private static NotificationChannel DefaultChannel => new NotificationChannel("default", "Default", "Default channel");

        private static NotificationsConfig ConfigWithDefaultChannel() => new NotificationsConfig
        {
            Channels = new[] { DefaultChannel },
            DefaultChannelId = "default",
        };

        [Test]
        public void Schedule_BeforeInitialize_Throws()
        {
            _service = new NotificationService(new InMemoryNotificationScheduler());
            var request = new NotificationRequest(new NotificationId("k"), "t", "b", NotificationTrigger.AfterDelay(TimeSpan.FromMinutes(1)), "default");

            Assert.Throws<InvalidOperationException>(() => _service.Schedule(request));
        }

        [Test]
        public void Initialize_WithNoChannels_Throws()
        {
            _service = new NotificationService(new InMemoryNotificationScheduler());
            Assert.Throws<ArgumentException>(() => _service.Initialize(new NotificationsConfig { Channels = Array.Empty<NotificationChannel>() }));
        }

        [Test]
        public void Initialize_CalledTwice_IsIdempotent()
        {
            _service = new NotificationService(new InMemoryNotificationScheduler());
            _service.Initialize(ConfigWithDefaultChannel());
            Assert.DoesNotThrow(() => _service.Initialize(ConfigWithDefaultChannel()));
        }

        [Test]
        public void Schedule_UnknownChannel_Throws()
        {
            _service = new NotificationService(new InMemoryNotificationScheduler());
            _service.Initialize(ConfigWithDefaultChannel());

            var request = new NotificationRequest(new NotificationId("k"), "t", "b", NotificationTrigger.AfterDelay(TimeSpan.FromMinutes(1)), "not-registered");

            Assert.Throws<ArgumentException>(() => _service.Schedule(request));
        }

        [Test]
        public void Schedule_EmptyChannel_FallsBackToDefaultChannelId()
        {
            var scheduler = new InMemoryNotificationScheduler();
            _service = new NotificationService(scheduler);
            _service.Initialize(ConfigWithDefaultChannel());

            var request = new NotificationRequest(new NotificationId("k"), "t", "b", NotificationTrigger.AfterDelay(TimeSpan.FromMinutes(1)), channelId: null);

            var result = _service.Schedule(request);

            Assert.AreEqual(ScheduleOutcome.Scheduled, result.Outcome);
            Assert.IsTrue(_service.IsScheduled(new NotificationId("k")));
        }

        [Test]
        public void Schedule_PermissionDenied_ReturnsPermissionDeniedAndDoesNotSchedule()
        {
            var scheduler = new InMemoryNotificationScheduler { CurrentPermission = NotificationPermission.Denied };
            _service = new NotificationService(scheduler);
            _service.Initialize(ConfigWithDefaultChannel());

            var id = new NotificationId("k");
            var request = new NotificationRequest(id, "t", "b", NotificationTrigger.AfterDelay(TimeSpan.FromMinutes(1)), "default");

            var result = _service.Schedule(request);

            Assert.AreEqual(ScheduleOutcome.PermissionDenied, result.Outcome);
            Assert.IsFalse(_service.IsScheduled(id));
        }

        [Test]
        public void Schedule_OneShot_Rescheduling_CancelsPrevious_AndReturnsScheduledAgain()
        {
            var scheduler = new InMemoryNotificationScheduler();
            _service = new NotificationService(scheduler);
            _service.Initialize(ConfigWithDefaultChannel());

            var id = new NotificationId("k");
            var first = new NotificationRequest(id, "first", "b", NotificationTrigger.AfterDelay(TimeSpan.FromMinutes(1)), "default");
            var second = new NotificationRequest(id, "second", "b", NotificationTrigger.AfterDelay(TimeSpan.FromMinutes(5)), "default");

            var firstResult = _service.Schedule(first);
            var secondResult = _service.Schedule(second);

            Assert.AreEqual(ScheduleOutcome.Scheduled, firstResult.Outcome);
            Assert.AreEqual(ScheduleOutcome.Scheduled, secondResult.Outcome);
            Assert.IsTrue(_service.IsScheduled(id));
        }

        [Test]
        public void Schedule_Repeating_SecondCall_ReturnsAlreadyScheduled_AndKeepsFirst()
        {
            var scheduler = new InMemoryNotificationScheduler();
            _service = new NotificationService(scheduler);
            _service.Initialize(ConfigWithDefaultChannel());

            var id = new NotificationId("k");
            var first = new NotificationRequest(id, "first", "b", NotificationTrigger.DailyAt(9, 0), "default");
            var second = new NotificationRequest(id, "second", "b", NotificationTrigger.DailyAt(9, 0), "default");

            var firstResult = _service.Schedule(first);
            var secondResult = _service.Schedule(second);

            Assert.AreEqual(ScheduleOutcome.Scheduled, firstResult.Outcome);
            Assert.AreEqual(ScheduleOutcome.AlreadyScheduled, secondResult.Outcome);
        }

        [Test]
        public void Cancel_RemovesScheduledNotification()
        {
            var scheduler = new InMemoryNotificationScheduler();
            _service = new NotificationService(scheduler);
            _service.Initialize(ConfigWithDefaultChannel());

            var id = new NotificationId("k");
            _service.Schedule(new NotificationRequest(id, "t", "b", NotificationTrigger.AfterDelay(TimeSpan.FromMinutes(1)), "default"));
            Assert.IsTrue(_service.IsScheduled(id));

            _service.Cancel(id);

            Assert.IsFalse(_service.IsScheduled(id));
        }

        [Test]
        public void CancelAll_ClearsEverything()
        {
            var scheduler = new InMemoryNotificationScheduler();
            _service = new NotificationService(scheduler);
            _service.Initialize(ConfigWithDefaultChannel());

            var a = new NotificationId("a");
            var b = new NotificationId("b");
            _service.Schedule(new NotificationRequest(a, "t", "b", NotificationTrigger.AfterDelay(TimeSpan.FromMinutes(1)), "default"));
            _service.Schedule(new NotificationRequest(b, "t", "b", NotificationTrigger.AfterDelay(TimeSpan.FromMinutes(1)), "default"));

            _service.CancelAll();

            Assert.IsFalse(_service.IsScheduled(a));
            Assert.IsFalse(_service.IsScheduled(b));
        }

        [Test]
        public void Schedule_NoRequestIcons_FallsBackToConfigDefaults()
        {
            var scheduler = new InMemoryNotificationScheduler();
            _service = new NotificationService(scheduler);
            var config = ConfigWithDefaultChannel();
            config.DefaultSmallIcon = "config_small";
            config.DefaultLargeIcon = "config_large";
            _service.Initialize(config);

            var id = new NotificationId("k");
            _service.Schedule(new NotificationRequest(id, "t", "b", NotificationTrigger.AfterDelay(TimeSpan.FromMinutes(1)), "default"));

            Assert.IsTrue(scheduler.TryGetScheduled(id, out var scheduled));
            Assert.AreEqual("config_small", scheduled.SmallIcon);
            Assert.AreEqual("config_large", scheduled.LargeIcon);
        }

        [Test]
        public void Schedule_RequestIcons_OverrideConfigDefaults()
        {
            var scheduler = new InMemoryNotificationScheduler();
            _service = new NotificationService(scheduler);
            var config = ConfigWithDefaultChannel();
            config.DefaultSmallIcon = "config_small";
            config.DefaultLargeIcon = "config_large";
            _service.Initialize(config);

            var id = new NotificationId("k");
            _service.Schedule(new NotificationRequest(
                id, "t", "b", NotificationTrigger.AfterDelay(TimeSpan.FromMinutes(1)), "default",
                smallIcon: "request_small", largeIcon: "request_large"));

            Assert.IsTrue(scheduler.TryGetScheduled(id, out var scheduled));
            Assert.AreEqual("request_small", scheduled.SmallIcon);
            Assert.AreEqual("request_large", scheduled.LargeIcon);
        }

        [Test]
        public async Task GetLaunchNotificationAsync_IsCached_NotConsumeOnce()
        {
            var scheduler = new InMemoryNotificationScheduler
            {
                SimulatedLaunchNotification = new LaunchNotification("daily-reward", "default", "level=3", "t", "b"),
            };
            _service = new NotificationService(scheduler);
            _service.Initialize(ConfigWithDefaultChannel());

            var first = await _service.GetLaunchNotificationAsync();
            scheduler.SimulatedLaunchNotification = null; // change underlying source after the first query
            var second = await _service.GetLaunchNotificationAsync();

            Assert.IsTrue(first.HasValue);
            Assert.IsTrue(second.HasValue); // still cached, not re-queried
            Assert.AreEqual(first.Value.Key, second.Value.Key);
        }

        [Test]
        public void Dispose_BeforeInitialize_DoesNotThrow()
        {
            _service = new NotificationService(new InMemoryNotificationScheduler());

            Assert.DoesNotThrow(() => _service.Dispose());
        }

        [Test]
        public void Dispose_CalledTwice_IsIdempotent()
        {
            _service = new NotificationService(new InMemoryNotificationScheduler());
            _service.Initialize(ConfigWithDefaultChannel()); // ClearDeliveredOnAppFocus defaults true — actually hooks Application.focusChanged

            _service.Dispose();

            Assert.DoesNotThrow(() => _service.Dispose());
        }
    }
}
