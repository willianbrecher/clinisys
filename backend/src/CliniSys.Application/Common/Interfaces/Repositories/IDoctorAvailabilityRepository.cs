using CliniSys.Domain.Entities;

namespace CliniSys.Application.Common.Interfaces.Repositories;

/// <summary>Repository for a doctor's working periods and time off.</summary>
public interface IDoctorAvailabilityRepository
{
    /// <summary>Returns the doctor's working periods, ordered by weekday and start time.</summary>
    /// <param name="doctorId">Doctor identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    Task<List<DoctorWorkingPeriod>> GetWorkingPeriodsAsync(Guid doctorId, CancellationToken ct = default);

    /// <summary>Stages the replacement of all the doctor's working periods.</summary>
    /// <param name="doctorId">Doctor identifier.</param>
    /// <param name="periods">The new periods.</param>
    /// <param name="ct">Cancellation token.</param>
    Task ReplaceWorkingPeriodsAsync(
        Guid doctorId, IEnumerable<DoctorWorkingPeriod> periods, CancellationToken ct = default);

    /// <summary>Returns the doctor's time off overlapping a range, ordered by start.</summary>
    /// <param name="doctorId">Doctor identifier.</param>
    /// <param name="from">Range start.</param>
    /// <param name="to">Range end (exclusive).</param>
    /// <param name="ct">Cancellation token.</param>
    Task<List<DoctorTimeOff>> GetTimeOffAsync(
        Guid doctorId, DateTime from, DateTime to, CancellationToken ct = default);

    /// <summary>Finds a time-off entry of the given doctor. Returns <see langword="null"/> if none.</summary>
    /// <param name="doctorId">Doctor identifier.</param>
    /// <param name="id">Time-off identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    Task<DoctorTimeOff?> GetTimeOffByIdAsync(Guid doctorId, Guid id, CancellationToken ct = default);

    /// <summary>Stages a new time-off entry.</summary>
    /// <param name="timeOff">The entry to add.</param>
    /// <param name="ct">Cancellation token.</param>
    Task AddTimeOffAsync(DoctorTimeOff timeOff, CancellationToken ct = default);

    /// <summary>Stages the removal of a time-off entry.</summary>
    /// <param name="timeOff">The entry to remove.</param>
    void RemoveTimeOff(DoctorTimeOff timeOff);

    /// <summary>Persists all staged changes.</summary>
    /// <param name="ct">Cancellation token.</param>
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}
