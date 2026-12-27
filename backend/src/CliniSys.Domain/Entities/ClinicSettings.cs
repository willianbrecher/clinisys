namespace CliniSys.Domain.Entities;

/// <summary>Singleton row storing clinic-wide configuration.</summary>
public class ClinicSettings
{
    /// <summary>Primary key (only one row exists).</summary>
    public Guid Id { get; set; }
    /// <summary>Time the clinic opens each working day.</summary>
    public TimeOnly OpenTime { get; set; }
    /// <summary>Time the clinic closes each working day.</summary>
    public TimeOnly CloseTime { get; set; }
    /// <summary>Comma-separated weekday numbers, 0=Sun…6=Sat (e.g. <c>"1,2,3,4,5"</c>).</summary>
    public string OpenDays { get; set; } = "1,2,3,4,5";
    /// <summary>Optional clinic logo as a base64 data URI. <see langword="null"/> means no logo.</summary>
    public string? LogoBase64 { get; set; }
    /// <summary>IANA time zone the clinic operates in.</summary>
    public string TimeZoneId { get; set; } = "America/Sao_Paulo";
    /// <summary>Clinic name shown to patients. Empty when not set.</summary>
    public string Name { get; set; } = string.Empty;
    /// <summary>Clinic address shown to patients. Empty when not set.</summary>
    public string Address { get; set; } = string.Empty;
    /// <summary>Clinic phone shown to patients. Empty when not set.</summary>
    public string Phone { get; set; } = string.Empty;
    /// <summary>Whether patients are emailed before their appointments.</summary>
    public bool RemindersEnabled { get; set; }
    /// <summary>Hours before the appointment when the reminder is due.</summary>
    public int ReminderHoursBefore { get; set; } = 24;
    /// <summary>Language of the reminders: en-US, pt-BR or es-ES.</summary>
    public string ReminderLanguage { get; set; } = "pt-BR";
}
