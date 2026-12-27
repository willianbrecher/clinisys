using CliniSys.Domain.Enums;

namespace CliniSys.Domain.Entities;

/// <summary>An appointment scheduled between a patient and a doctor.</summary>
public class Appointment
{
    /// <summary>Primary key.</summary>
    public Guid Id { get; set; }
    /// <summary>FK to the patient.</summary>
    public Guid PatientId { get; set; }
    /// <summary>Navigation property to the patient.</summary>
    public Patient Patient { get; set; } = null!;
    /// <summary>FK to the doctor.</summary>
    public Guid DoctorId { get; set; }
    /// <summary>Navigation property to the doctor.</summary>
    public Doctor Doctor { get; set; } = null!;
    /// <summary>FK to the appointment type, if any.</summary>
    public Guid? AppointmentTypeId { get; set; }
    /// <summary>Navigation property to the appointment type.</summary>
    public AppointmentType? AppointmentType { get; set; }
    /// <summary>UTC date and time the appointment starts.</summary>
    public DateTime StartsAt { get; set; }
    /// <summary>UTC instant when the current start time was set.</summary>
    public DateTime ScheduledAt { get; set; }
    /// <summary>Duration in minutes.</summary>
    public int DurationMinutes { get; set; }
    /// <summary>Current lifecycle status.</summary>
    public AppointmentStatus Status { get; set; } = AppointmentStatus.Scheduled;
    /// <summary>UTC instant when the patient checked in.</summary>
    public DateTime? ArrivedAt { get; set; }
    /// <summary>UTC instant when the visit started.</summary>
    public DateTime? VisitStartedAt { get; set; }
    /// <summary>UTC instant when a visit that was started ended.</summary>
    public DateTime? VisitEndedAt { get; set; }
    /// <summary>Status that undoing the check-in, or a start without check-in, goes back to.</summary>
    public AppointmentStatus? StatusBeforeVisit { get; set; }
    /// <summary>Optional appointment notes.</summary>
    public string? Notes { get; set; }
    /// <summary>UTC timestamp when created.</summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
