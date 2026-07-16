using NUnit.Framework;

namespace KidzDev.Unity.Notifications.Tests
{
    sealed class NotificationEnvelopeCodecTests
    {
        [Test]
        public void EncodeThenDecode_RoundTrips()
        {
            var payload = NotificationEnvelopeCodec.Encode("daily-reward", "level=3");

            var decoded = NotificationEnvelopeCodec.TryDecode(payload, out var key, out var data);

            Assert.IsTrue(decoded);
            Assert.AreEqual("daily-reward", key);
            Assert.AreEqual("level=3", data);
        }

        [Test]
        public void Encode_NullData_RoundTripsAsEmptyString()
        {
            var payload = NotificationEnvelopeCodec.Encode("daily-reward", null);

            NotificationEnvelopeCodec.TryDecode(payload, out _, out var data);

            Assert.AreEqual(string.Empty, data);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("not json")]
        [TestCase("{\"d\":\"missing key field\"}")]
        public void TryDecode_InvalidPayload_ReturnsFalse(string payload)
        {
            var decoded = NotificationEnvelopeCodec.TryDecode(payload, out var key, out var data);

            Assert.IsFalse(decoded);
            Assert.IsNull(key);
            Assert.IsNull(data);
        }
    }
}
