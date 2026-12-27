namespace CliniSys.Domain.Entities;

/// <summary>A kind of appointment offered by the clinic.</summary>
public class AppointmentType
{
    /// <summary>Primary key.</summary>
    public Guid Id { get; set; }
    /// <summary>Unique name, ignoring case.</summary>
    public string Name { get; set; } = string.Empty;
    /// <summary>Duration suggested when booking, in minutes.</summary>
    public int DefaultDurationMinutes { get; set; }
    /// <summary>Color in #RRGGBB format.</summary>
    public string Color { get; set; } = string.Empty;
    /// <summary>False when it can no longer be assigned to appointments.</summary>
    public bool IsActive { get; set; } = true;
}
