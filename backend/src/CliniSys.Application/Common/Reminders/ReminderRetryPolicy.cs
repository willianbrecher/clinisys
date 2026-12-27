namespace CliniSys.Application.Common.Reminders;

/// <summary>How often and when a reminder is tried again.</summary>
public static class ReminderRetryPolicy
{
    /// <summary>Attempts before giving up.</summary>
    public const int MaxAttempts = 3;
    /// <summary>Wait after the first attempt.</summary>
    public static readonly TimeSpan FirstWait = TimeSpan.FromMinutes(5);
    /// <summary>Wait after later attempts.</summary>
    public static readonly TimeSpan LaterWait = TimeSpan.FromMinutes(15);
}
