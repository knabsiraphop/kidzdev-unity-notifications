using NUnit.Framework;
using UnityEngine;

namespace KidzDev.Unity.Notifications.Tests
{
    sealed class NotificationsConfigAssetTests
    {
        [Test]
        public void ToConfig_MapsAllFields_IncludingMultipleChannels()
        {
            var asset = ScriptableObject.CreateInstance<NotificationsConfigAsset>();
            try
            {
                asset.channels = new[]
                {
                    new NotificationsConfigAsset.ChannelDefinition { id = "a", name = "A", description = "channel a", importance = NotificationChannelImportance.High },
                    new NotificationsConfigAsset.ChannelDefinition { id = "b", name = "B", description = "channel b", importance = NotificationChannelImportance.Low },
                };
                asset.defaultChannelId = "a";
                asset.defaultSmallIcon = "small";
                asset.defaultLargeIcon = "large";
                asset.clearDeliveredOnAppFocus = false;

                var config = asset.ToConfig();

                Assert.AreEqual(2, config.Channels.Length);
                Assert.AreEqual("a", config.Channels[0].Id);
                Assert.AreEqual("A", config.Channels[0].Name);
                Assert.AreEqual(NotificationChannelImportance.High, config.Channels[0].Importance);
                Assert.AreEqual("b", config.Channels[1].Id);
                Assert.AreEqual("a", config.DefaultChannelId);
                Assert.AreEqual("small", config.DefaultSmallIcon);
                Assert.AreEqual("large", config.DefaultLargeIcon);
                Assert.IsFalse(config.ClearDeliveredOnAppFocus);
            }
            finally
            {
                Object.DestroyImmediate(asset);
            }
        }

        [Test]
        public void ToConfig_NullChannels_YieldsEmptyArray_NotNull()
        {
            var asset = ScriptableObject.CreateInstance<NotificationsConfigAsset>();
            try
            {
                asset.channels = null;

                var config = asset.ToConfig();

                Assert.IsNotNull(config.Channels);
                Assert.AreEqual(0, config.Channels.Length);
            }
            finally
            {
                Object.DestroyImmediate(asset);
            }
        }
    }
}
