using System;

namespace KidzDev.Unity.Notifications
{
    // One construction path only. AndroidId and IosIdentifier both derive from Key so a
    // per-platform hand-mapping (and the class of copy-paste bug that produces) is impossible.
    public readonly struct NotificationId : IEquatable<NotificationId>
    {
        public string Key { get; }
        internal int AndroidId { get; }
        internal string IosIdentifier => Key;

        public NotificationId(string key)
        {
            if (string.IsNullOrEmpty(key))
                throw new ArgumentException("Notification key must not be null or empty.", nameof(key));

            Key = key;
            AndroidId = Fnv1a32.Hash(key);
        }

        public bool Equals(NotificationId other) => Key == other.Key;
        public override bool Equals(object obj) => obj is NotificationId other && Equals(other);
        public override int GetHashCode() => Key != null ? Key.GetHashCode() : 0;
        public override string ToString() => Key ?? string.Empty;

        public static bool operator ==(NotificationId left, NotificationId right) => left.Equals(right);
        public static bool operator !=(NotificationId left, NotificationId right) => !left.Equals(right);
    }
}
