namespace CliniSys.Domain.Enums;

/// <summary>State of an appointment reminder.</summary>
public enum ReminderStatus
{
    /// <summary>Being sent.</summary>
    Sending,
    /// <summary>Not sent yet, and will be tried again.</summary>
    Retrying,
    /// <summary>Accepted by the mail server.</summary>
    Sent,
    /// <summary>Not sent, or not known to have been sent, and won't be tried again.</summary>
    Failed,
    /// <summary>Not sent on purpose.</summary>
    Skipped
}
