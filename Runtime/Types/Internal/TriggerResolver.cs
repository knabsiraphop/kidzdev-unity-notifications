using System;

namespace KidzDev.Unity.Notifications
{
    // Pure date-math for the Android alarm model specifically (fixed 24h DailyAt repeat, DST
    // drift — see NotificationTrigger's own doc comment). Lives here, unguarded, so it's covered
    // by EditMode tests: the real AndroidNotificationScheduler.cs is #if UNITY_ANDROID guarded and
    // never compiles in an Editor whose active build target isn't Android, so this logic would
    // otherwise ship with zero test coverage despite being fully platform-agnostic.
    internal static class TriggerResolver
    {
        internal static DateTime ResolveFireTime(NotificationTrigger trigger, DateTime now)
        {
            switch (trigger.Kind)
            {
                case NotificationTrigger.TriggerKind.AfterDelay:
                case NotificationTrigger.TriggerKind.EveryInterval:
                    return now + trigger.Delay;
                case NotificationTrigger.TriggerKind.At:
                    return trigger.AtTime;
                case NotificationTrigger.TriggerKind.DailyAt:
                    var next = new DateTime(now.Year, now.Month, now.Day, trigger.Hour, trigger.Minute, 0);
                    if (next <= now)
                        next = next.AddDays(1);
                    return next;
                default:
                    throw new ArgumentOutOfRangeException(nameof(trigger));
            }
        }

        internal static TimeSpan? ResolveRepeatInterval(NotificationTrigger trigger)
        {
            switch (trigger.Kind)
            {
                case NotificationTrigger.TriggerKind.EveryInterval:
                    return trigger.Delay;
                case NotificationTrigger.TriggerKind.DailyAt:
                    return TimeSpan.FromDays(1);
                default:
                    return null;
            }
        }
    }
}
