namespace KidzDev.Unity.Notifications
{
    // Android: registers a real notification channel. iOS: id is stamped into ThreadIdentifier
    // for Notification Center grouping — the honest iOS analog, not CategoryIdentifier (that's
    // for action buttons, out of scope here).
    public readonly struct NotificationChannel
    {
        public string Id { get; }
        public string Name { get; }
        public string Description { get; }
        public NotificationChannelImportance Importance { get; }

        public NotificationChannel(string id, string name, string description, NotificationChannelImportance importance = NotificationChannelImportance.Default)
        {
            Id = id;
            Name = name;
            Description = description;
            Importance = importance;
        }
    }
}
