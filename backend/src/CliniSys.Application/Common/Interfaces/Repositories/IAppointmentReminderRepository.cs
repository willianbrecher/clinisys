using CliniSys.Application.Common.Reminders;
using CliniSys.Domain.Entities;
using CliniSys.Domain.Enums;

namespace CliniSys.Application.Common.Interfaces.Repositories;

/// <summary>Repository for <see cref="AppointmentReminder"/>. Every write is saved at once.</summary>
public interface IAppointmentReminderRepository
{
    /// <summary>Marks as interrupted the reminders that have been in Sending for too long.</summary>
    /// <param name="startedBefore">UTC limit for the last change.</param>
    /// <param name="utcNow">Current UTC instant.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Number of reminders changed.</returns>
    Task<int> FailInterruptedAsync(DateTime startedBefore, DateTime utcNow, CancellationToken ct = default);

    /// <summary>Returns the new reminders that are due and the retries whose wait is over, soonest appointment first.</summary>
    /// <param name="clinicNow">Current clinic wall-clock time.</param>
    /// <param name="hoursBefore">Hours before the appointment when reminders are due.</param>
    /// <param name="utcNow">Current UTC instant.</param>
    /// <param name="limit">Maximum number of items.</param>
    /// <param name="ct">Cancellation token.</param>
    Task<List<DueReminder>> GetDueAsync(
        DateTime clinicNow, int hoursBefore, DateTime utcNow, int limit, CancellationToken ct = default);

    /// <summary>Reads an appointment with its patient and doctor, without tracking it.</summary>
    /// <param name="appointmentId">Appointment identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    Task<Appointment?> GetAppointmentAsync(Guid appointmentId, CancellationToken ct = default);

    /// <summary>Adds a reminder.</summary>
    /// <param name="reminder">Reminder to add.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>False when the booked time already has a reminder.</returns>
    Task<bool> TryAddAsync(AppointmentReminder reminder, CancellationToken ct = default);

    /// <summary>Moves a waiting reminder to Sending and counts the attempt.</summary>
    /// <param name="retry">The retry, as read.</param>
    /// <param name="utcNow">Current UTC instant.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>False when the reminder changed since it was read.</returns>
    Task<bool> TryStartRetryAsync(ReminderRetry retry, DateTime utcNow, CancellationToken ct = default);

    /// <summary>Ends a waiting reminder without another attempt.</summary>
    /// <param name="retry">The retry, as read.</param>
    /// <param name="skipReason">Reason to skip it, or <see langword="null"/> to fail it with its last reason.</param>
    /// <param name="utcNow">Current UTC instant.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>False when the reminder changed since it was read.</returns>
    Task<bool> TryCloseRetryAsync(
        ReminderRetry retry, ReminderReason? skipReason, DateTime utcNow, CancellationToken ct = default);

    /// <summary>Saves the result of an attempt.</summary>
    /// <param name="reminderId">Reminder identifier.</param>
    /// <param name="status">New state.</param>
    /// <param name="reason">Why it wasn't sent, if so.</param>
    /// <param name="utcNow">Current UTC instant.</param>
    /// <param name="ct">Cancellation token.</param>
    Task FinishAsync(
        Guid reminderId, ReminderStatus status, ReminderReason? reason, DateTime utcNow, CancellationToken ct = default);

    /// <summary>Returns the reminders for the current time of each appointment, by appointment identifier.</summary>
    /// <param name="appointmentIds">Appointment identifiers.</param>
    /// <param name="ct">Cancellation token.</param>
    Task<IReadOnlyDictionary<Guid, AppointmentReminder>> GetCurrentAsync(
        IReadOnlyCollection<Guid> appointmentIds, CancellationToken ct = default);
}
