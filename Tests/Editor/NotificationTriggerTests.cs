using System;
using NUnit.Framework;

namespace KidzDev.Unity.Notifications.Tests
{
    sealed class NotificationTriggerTests
    {
        [Test]
        public void AfterDelay_IsNotRepeating()
        {
            Assert.IsFalse(NotificationTrigger.AfterDelay(TimeSpan.FromMinutes(5)).IsRepeating);
        }

        [Test]
        public void At_IsNotRepeating()
        {
            Assert.IsFalse(NotificationTrigger.At(DateTime.Now.AddHours(1)).IsRepeating);
        }

        [Test]
        public void EveryInterval_IsRepeating()
        {
            Assert.IsTrue(NotificationTrigger.EveryInterval(TimeSpan.FromMinutes(5)).IsRepeating);
        }

        [Test]
        public void DailyAt_IsRepeating()
        {
            Assert.IsTrue(NotificationTrigger.DailyAt(9, 0).IsRepeating);
        }

        [Test]
        public void AfterDelay_NegativeDelay_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => NotificationTrigger.AfterDelay(TimeSpan.FromSeconds(-1)));
        }

        [Test]
        public void EveryInterval_BelowIosFloor_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => NotificationTrigger.EveryInterval(TimeSpan.FromSeconds(59)));
        }

        [Test]
        public void EveryInterval_AtIosFloor_DoesNotThrow()
        {
            Assert.DoesNotThrow(() => NotificationTrigger.EveryInterval(TimeSpan.FromSeconds(60)));
        }

        [TestCase(-1, 0)]
        [TestCase(24, 0)]
        [TestCase(0, -1)]
        [TestCase(0, 60)]
        public void DailyAt_OutOfRangeHourOrMinute_Throws(int hour, int minute)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => NotificationTrigger.DailyAt(hour, minute));
        }

        [Test]
        public void At_UtcInput_IsConvertedToLocal()
        {
            var utc = DateTime.UtcNow.AddHours(1);
            var trigger = NotificationTrigger.At(utc);

            Assert.AreEqual(DateTimeKind.Local, trigger.AtTime.Kind);
            Assert.AreEqual(utc.ToLocalTime(), trigger.AtTime);
        }
    }
}
