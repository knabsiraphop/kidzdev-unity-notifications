namespace KidzDev.Unity.Notifications
{
    // Typed result — expected failures (no permission, unsupported platform) are represented,
    // never thrown.
    public readonly struct ScheduleResult
    {
        public ScheduleOutcome Outcome { get; }
        public string Error { get; }   // set only when Outcome == Failed

        public bool Success => Outcome == ScheduleOutcome.Scheduled || Outcome == ScheduleOutcome.AlreadyScheduled;

        private ScheduleResult(ScheduleOutcome outcome, string error)
        {
            Outcome = outcome;
            Error = error;
        }

        internal static ScheduleResult Scheduled() => new ScheduleResult(ScheduleOutcome.Scheduled, null);
        internal static ScheduleResult AlreadyScheduled() => new ScheduleResult(ScheduleOutcome.AlreadyScheduled, null);
        internal static ScheduleResult PermissionDenied() => new ScheduleResult(ScheduleOutcome.PermissionDenied, null);
        internal static ScheduleResult NotSupported() => new ScheduleResult(ScheduleOutcome.NotSupported, null);
        internal static ScheduleResult Failed(string error) => new ScheduleResult(ScheduleOutcome.Failed, error);
    }
}
