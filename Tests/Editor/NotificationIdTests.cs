using System;
using NUnit.Framework;

namespace KidzDev.Unity.Notifications.Tests
{
    sealed class NotificationIdTests
    {
        [Test]
        public void Constructor_EmptyOrNullKey_Throws()
        {
            Assert.Throws<ArgumentException>(() => new NotificationId(string.Empty));
            Assert.Throws<ArgumentException>(() => new NotificationId(null));
        }

        [Test]
        public void IosIdentifier_EqualsKey()
        {
            var id = new NotificationId("daily-reward");
            Assert.AreEqual("daily-reward", id.Key);
            Assert.AreEqual("daily-reward", id.IosIdentifier);
        }

        [Test]
        public void SameKey_ProducesSameAndroidId_Deterministically()
        {
            var a = new NotificationId("daily-reward");
            var b = new NotificationId("daily-reward");

            Assert.AreEqual(a.AndroidId, b.AndroidId);
        }

        [Test]
        public void DifferentKeys_ProduceDifferentAndroidIds_ForThisSampleSet()
        {
            var keys = new[] { "daily-reward", "stamina-full", "work-complete", "friend-request" };
            var ids = Array.ConvertAll(keys, key => new NotificationId(key).AndroidId);

            CollectionAssert.AllItemsAreUnique(ids);
        }

        [Test]
        public void AndroidId_IsNonNegative()
        {
            var id = new NotificationId("daily-reward");
            Assert.GreaterOrEqual(id.AndroidId, 0);
        }

        [Test]
        public void Equality_IsByKey()
        {
            var a = new NotificationId("daily-reward");
            var b = new NotificationId("daily-reward");
            var c = new NotificationId("stamina-full");

            Assert.AreEqual(a, b);
            Assert.IsTrue(a == b);
            Assert.AreNotEqual(a, c);
            Assert.IsTrue(a != c);
        }
    }
}
