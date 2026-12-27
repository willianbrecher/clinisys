namespace CliniSys.Domain.Enums;

/// <summary>Why an appointment reminder was skipped or failed.</summary>
public enum ReminderReason
{
    /// <summary>The appointment got its current time after the reminder was due.</summary>
    BookedTooLate,
    /// <summary>The patient asked not to receive reminders.</summary>
    OptedOut,
    /// <summary>The patient has no email.</summary>
    NoEmail,
    /// <summary>The patient is inactive.</summary>
    InactivePatient,
    /// <summary>The mail server couldn't be used.</summary>
    MailServer,
    /// <summary>The mail server refused the message.</summary>
    Rejected,
    /// <summary>The send stopped halfway, so the message may have gone out.</summary>
    Interrupted
}
