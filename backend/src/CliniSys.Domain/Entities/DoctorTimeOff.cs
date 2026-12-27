namespace CliniSys.Domain.Entities;

/// <summary>A range in which a doctor is unavailable.</summary>
public class DoctorTimeOff
{
    /// <summary>Primary key.</summary>
    public Guid Id { get; set; }
    /// <summary>FK to the doctor.</summary>
    public Guid DoctorId { get; set; }
    /// <summary>Start, in the clinic's wall-clock time.</summary>
    public DateTime StartsAt { get; set; }
    /// <summary>End (exclusive), in the clinic's wall-clock time.</summary>
    public DateTime EndsAt { get; set; }
    /// <summary>Optional reason.</summary>
    public string? Reason { get; set; }
}
