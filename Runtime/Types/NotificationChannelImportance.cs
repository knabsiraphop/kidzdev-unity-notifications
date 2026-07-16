namespace KidzDev.Unity.Notifications
{
    // Own enum — do not leak Unity's Android-only Importance type through the seam.
    public enum NotificationChannelImportance
    {
        Low,
        Default,
        High
    }
}
