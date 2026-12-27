namespace CliniSys.Domain.Entities;

/// <summary>A weekly period in which a doctor works. A doctor without any follows the clinic hours.</summary>
public class DoctorWorkingPeriod
{
    /// <summary>Primary key.</summary>
    public Guid Id { get; set; }
    /// <summary>FK to the doctor.</summary>
    public Guid DoctorId { get; set; }
    /// <summary>Day of the week.</summary>
    public DayOfWeek DayOfWeek { get; set; }
    /// <summary>Time the period starts.</summary>
    public TimeOnly StartTime { get; set; }
    /// <summary>Time the period ends.</summary>
    public TimeOnly EndTime { get; set; }
}
