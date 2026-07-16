using System;

namespace KidzDev.Unity.Notifications
{
    // Wraps every scheduled notification's payload so the launch-notification path can recover
    // NotificationId.Key even on Android, where the id delivered by the OS is a one-way FNV hash.
    [Serializable]
    internal sealed class NotificationEnvelope
    {
        public string k;
        public string d;
    }
}
