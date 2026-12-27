namespace CliniSys.Application.Common.Reminders;

/// <summary>A reminder ready to be processed.</summary>
/// <param name="AppointmentId">Appointment identifier.</param>
/// <param name="Retry">The earlier attempt, or <see langword="null"/> for a new reminder.</param>
public record DueReminder(Guid AppointmentId, ReminderRetry? Retry = null);

/// <summary>A reminder waiting for another attempt.</summary>
/// <param name="ReminderId">Reminder identifier.</param>
/// <param name="ScheduledAt">The booked time it belongs to.</param>
/// <param name="Attempts">Times it was tried.</param>
public record ReminderRetry(Guid ReminderId, DateTime ScheduledAt, int Attempts);
