using CliniSys.Domain.Enums;

namespace CliniSys.Domain.Entities;

/// <summary>The reminder of an appointment at one of the times it was booked for.</summary>
public class AppointmentReminder
{
    /// <summary>Primary key.</summary>
    public Guid Id { get; set; }
    /// <summary>FK to the appointment.</summary>
    public Guid AppointmentId { get; set; }
    /// <summary>The appointment's <see cref="Appointment.ScheduledAt"/> when the reminder was processed.</summary>
    public DateTime ScheduledAt { get; set; }
    /// <summary>Current state.</summary>
    public ReminderStatus Status { get; set; }
    /// <summary>Why it was skipped or failed.</summary>
    public ReminderReason? Reason { get; set; }
    /// <summary>Times it was tried.</summary>
    public int Attempts { get; set; }
    /// <summary>UTC instant of the last change.</summary>
    public DateTime UpdatedAt { get; set; }
}
