namespace CliniSys.Application.Common.Interfaces;

/// <summary>Provides the current time in the clinic's configured time zone.</summary>
public interface IClinicClock
{
    /// <summary>Returns the clinic's current wall-clock time.</summary>
    /// <param name="ct">Cancellation token.</param>
    Task<DateTime> GetLocalNowAsync(CancellationToken ct = default);
}
