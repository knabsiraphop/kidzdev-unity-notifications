using System;
using NUnit.Framework;

namespace KidzDev.Unity.Notifications.Tests
{
    sealed class TriggerResolverTests
    {
        private static readonly DateTime Now = new DateTime(2026, 7, 15, 10, 0, 0);

        [Test]
        public void AfterDelay_FiresAtNowPlusDelay_NoRepeat()
        {
            var trigger = NotificationTrigger.AfterDelay(TimeSpan.FromMinutes(30));

            Assert.AreEqual(Now + TimeSpan.FromMinutes(30), TriggerResolver.ResolveFireTime(trigger, Now));
            Assert.IsNull(TriggerResolver.ResolveRepeatInterval(trigger));
        }

        [Test]
        public void EveryInterval_FiresAtNowPlusInterval_RepeatsAtSameInterval()
        {
            var interval = TimeSpan.FromMinutes(90);
            var trigger = NotificationTrigger.EveryInterval(interval);

            Assert.AreEqual(Now + interval, TriggerResolver.ResolveFireTime(trigger, Now));
            Assert.AreEqual(interval, TriggerResolver.ResolveRepeatInterval(trigger));
        }

        [Test]
        public void At_ReturnsAtTimeExactly_RegardlessOfNow_NoRepeat()
        {
            var at = new DateTime(2026, 8, 1, 9, 30, 0);
            var trigger = NotificationTrigger.At(at);

            Assert.AreEqual(at, TriggerResolver.ResolveFireTime(trigger, Now));
            Assert.IsNull(TriggerResolver.ResolveRepeatInterval(trigger));
        }

        [Test]
        public void DailyAt_LaterToday_FiresSameDay()
        {
            var trigger = NotificationTrigger.DailyAt(18, 0); // Now is 10:00

            var fireTime = TriggerResolver.ResolveFireTime(trigger, Now);

            Assert.AreEqual(new DateTime(2026, 7, 15, 18, 0, 0), fireTime);
        }

        [Test]
        public void DailyAt_ExactlyEqualToNow_RollsToTomorrow()
        {
            var trigger = NotificationTrigger.DailyAt(Now.Hour, Now.Minute); // 10:00, same as Now

            var fireTime = TriggerResolver.ResolveFireTime(trigger, Now);

            Assert.AreEqual(new DateTime(2026, 7, 16, 10, 0, 0), fireTime);
        }

        [Test]
        public void DailyAt_EarlierToday_RollsToTomorrow()
        {
            var trigger = NotificationTrigger.DailyAt(8, 0); // Now is 10:00

            var fireTime = TriggerResolver.ResolveFireTime(trigger, Now);

            Assert.AreEqual(new DateTime(2026, 7, 16, 8, 0, 0), fireTime);
        }

        [Test]
        public void DailyAt_RollsAcrossMonthAndYearBoundary()
        {
            var now = new DateTime(2026, 12, 31, 23, 30, 0);
            var trigger = NotificationTrigger.DailyAt(22, 0); // already past today

            var fireTime = TriggerResolver.ResolveFireTime(trigger, now);

            Assert.AreEqual(new DateTime(2027, 1, 1, 22, 0, 0), fireTime);
        }

        [Test]
        public void DailyAt_RepeatIntervalIsExactlyOneDay()
        {
            var trigger = NotificationTrigger.DailyAt(9, 0);

            Assert.AreEqual(TimeSpan.FromDays(1), TriggerResolver.ResolveRepeatInterval(trigger));
        }
    }
}
