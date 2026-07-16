namespace KidzDev.Unity.Notifications
{
    // Denied is a first-class terminal state (unlike the old myworld code, which awaited
    // specifically PermissionStatus.Allowed and hung forever on Denied).
    public enum NotificationPermission
    {
        NotDetermined,
        Granted,
        Denied,
        DeniedDontAskAgain
    }
}
