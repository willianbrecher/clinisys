using CliniSys.Application.Common.Interfaces;
using CliniSys.Application.Common.Interfaces.Repositories;

namespace CliniSys.Application.Queries.ClinicSettings.GetClinicSettings;

/// <summary>Clinic settings response model.</summary>
/// <param name="Id">Settings identifier.</param>
/// <param name="OpenTime">Opening time in HH:mm.</param>
/// <param name="CloseTime">Closing time in HH:mm.</param>
/// <param name="OpenDays">Comma-separated weekday numbers (0=Sun…6=Sat).</param>
/// <param name="LogoBase64">Base64 data URI or <see langword="null"/>.</param>
/// <param name="TimeZoneId">IANA time zone the clinic operates in.</param>
/// <param name="Name">Clinic name, or empty.</param>
/// <param name="Address">Clinic address, or empty.</param>
/// <param name="Phone">Clinic phone, or empty.</param>
/// <param name="RemindersEnabled">Whether patients are emailed before their appointments.</param>
/// <param name="ReminderHoursBefore">Hours before the appointment when the reminder is due.</param>
/// <param name="ReminderLanguage">Language of the reminders.</param>
public record ClinicSettingsModel(
    Guid Id, string OpenTime, string CloseTime, string OpenDays, string? LogoBase64, string TimeZoneId,
    string Name, string Address, string Phone,
    bool RemindersEnabled, int ReminderHoursBefore, string ReminderLanguage);

/// <summary>Handler for <see cref="GetClinicSettingsQuery"/>.</summary>
public class GetClinicSettingsQueryHandler : IQueryHandler<GetClinicSettingsQuery, ClinicSettingsModel>
{
    private readonly IClinicSettingsRepository _repo;
    /// <summary>Initialises the handler.</summary>
    /// <param name="repo">Clinic settings repository.</param>
    public GetClinicSettingsQueryHandler(IClinicSettingsRepository repo) => _repo = repo;

    /// <summary>Returns the current clinic settings.</summary>
    /// <param name="request">The query.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Clinic settings model.</returns>
    public async Task<ClinicSettingsModel> Handle(GetClinicSettingsQuery request, CancellationToken cancellationToken)
    {
        var s = await _repo.GetSingletonAsync(cancellationToken);
        return new ClinicSettingsModel(s.Id, s.OpenTime.ToString("HH:mm"),
            s.CloseTime.ToString("HH:mm"), s.OpenDays, s.LogoBase64, s.TimeZoneId,
            s.Name, s.Address, s.Phone,
            s.RemindersEnabled, s.ReminderHoursBefore, s.ReminderLanguage);
    }
}
