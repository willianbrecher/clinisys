using CliniSys.Application.Common.Interfaces;
using CliniSys.Application.Common.Interfaces.Repositories;

namespace CliniSys.Application.Common.Scheduling;

/// <summary><see cref="IClinicClock"/> based on the time zone in the clinic settings.</summary>
public class ClinicClock : IClinicClock
{
    private readonly IClinicSettingsRepository _settings;
    private readonly TimeProvider _time;

    /// <summary>Initialises the clock.</summary>
    /// <param name="settings">Clinic settings repository.</param>
    /// <param name="time">Source of the current instant.</param>
    public ClinicClock(IClinicSettingsRepository settings, TimeProvider time)
    {
        _settings = settings; _time = time;
    }

    /// <inheritdoc />
    public async Task<DateTime> GetLocalNowAsync(CancellationToken ct = default)
    {
        var clinic = await _settings.GetSingletonAsync(ct);
        var zone = TimeZoneInfo.FindSystemTimeZoneById(clinic.TimeZoneId);
        return TimeZoneInfo.ConvertTime(_time.GetUtcNow(), zone).DateTime;
    }
}
