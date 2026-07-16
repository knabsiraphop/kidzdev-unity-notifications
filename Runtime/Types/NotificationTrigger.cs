using System;

namespace KidzDev.Unity.Notifications
{
    // One closed union, four factories. IsRepeating is derived from Kind — never set independently —
    // so NotificationService's idempotency policy can't be pointed at the wrong request shape.
    public readonly struct NotificationTrigger
    {
        internal enum TriggerKind
        {
            AfterDelay,
            At,
            EveryInterval,
            DailyAt
        }

        internal TriggerKind Kind { get; }
        internal TimeSpan Delay { get; }       // AfterDelay, EveryInterval
        internal DateTime AtTime { get; }      // At (local time)
        internal int Hour { get; }             // DailyAt
        internal int Minute { get; }           // DailyAt

        public bool IsRepeating => Kind == TriggerKind.EveryInterval || Kind == TriggerKind.DailyAt;

        private NotificationTrigger(TriggerKind kind, TimeSpan delay, DateTime at, int hour, int minute)
        {
            Kind = kind;
            Delay = delay;
            AtTime = at;
            Hour = hour;
            Minute = minute;
        }

        public static NotificationTrigger AfterDelay(TimeSpan delay)
        {
            if (delay < TimeSpan.Zero)
                throw new ArgumentOutOfRangeException(nameof(delay), "Delay must not be negative.");
            return new NotificationTrigger(TriggerKind.AfterDelay, delay, default, 0, 0);
        }

        public static NotificationTrigger At(DateTime localTime)
        {
            var local = localTime.Kind == DateTimeKind.Utc ? localTime.ToLocalTime() : localTime;
            return new NotificationTrigger(TriggerKind.At, default, local, 0, 0);
        }

        // First fire is `now + interval` on both platforms (no independent initial delay —
        // aligned to iOS's weaker model). iOS floors repeat intervals at 60s.
        public static NotificationTrigger EveryInterval(TimeSpan interval)
        {
            if (interval < TimeSpan.FromSeconds(60))
                throw new ArgumentOutOfRangeException(nameof(interval), "Repeating interval must be at least 60 seconds (iOS floor).");
            return new NotificationTrigger(TriggerKind.EveryInterval, interval, default, 0, 0);
        }

        // Drifts across DST transitions on Android (fixed 24h alarm); iOS's calendar trigger does not.
        public static NotificationTrigger DailyAt(int hour, int minute)
        {
            if (hour < 0 || hour > 23)
                throw new ArgumentOutOfRangeException(nameof(hour));
            if (minute < 0 || minute > 59)
                throw new ArgumentOutOfRangeException(nameof(minute));
            return new NotificationTrigger(TriggerKind.DailyAt, default, default, hour, minute);
        }
    }
}
