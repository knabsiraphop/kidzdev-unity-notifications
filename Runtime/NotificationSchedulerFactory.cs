namespace KidzDev.Unity.Notifications
{
    // The one #if site in the whole runtime assembly. Every other file picks its target purely
    // by platform-restricted compilation (asmdef references), never by branching inside a method.
    internal static class NotificationSchedulerFactory
    {
        public static INotificationScheduler CreateForCurrentPlatform()
        {
#if UNITY_EDITOR
            return new InMemoryNotificationScheduler();
#elif UNITY_ANDROID
            return new AndroidNotificationScheduler();
#elif UNITY_IOS
            return new IosNotificationScheduler();
#else
            return new InMemoryNotificationScheduler();
#endif
        }
    }
}
