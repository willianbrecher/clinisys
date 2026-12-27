using CliniSys.Domain.Entities;
using CliniSys.Domain.Enums;

namespace CliniSys.Application.Common.Interfaces.Repositories;

/// <summary>What the report needs from each appointment.</summary>
/// <param name="DoctorId">Doctor identifier.</param>
/// <param name="StartsAt">Start in the clinic's wall-clock time.</param>
/// <param name="DurationMinutes">Duration in minutes.</param>
/// <param name="Status">Current status.</param>
public record ReportAppointment(Guid DoctorId, DateTime StartsAt, int DurationMinutes, AppointmentStatus Status);

/// <summary>What the report needs from each doctor.</summary>
/// <param name="Id">Doctor identifier.</param>
/// <param name="FullName">Doctor's name.</param>
/// <param name="IsActive">Whether the doctor is active.</param>
/// <param name="FirstAppointmentAt">Start of the doctor's first appointment, if any.</param>
public record ReportDoctor(Guid Id, string FullName, bool IsActive, DateTime? FirstAppointmentAt);

/// <summary>Read-only queries for reports. Ranges include <c>from</c> and leave out <c>to</c>.</summary>
public interface IReportRepository
{
    /// <summary>Returns the appointments that start in a range.</summary>
    /// <param name="from">Range start.</param>
    /// <param name="to">Range end.</param>
    /// <param name="doctorId">Optional doctor filter.</param>
    /// <param name="ct">Cancellation token.</param>
    Task<List<ReportAppointment>> GetAppointmentsAsync(
        DateTime from, DateTime to, Guid? doctorId, CancellationToken ct = default);

    /// <summary>Returns active and inactive doctors by name.</summary>
    /// <param name="doctorId">Optional doctor filter.</param>
    /// <param name="ct">Cancellation token.</param>
    Task<List<ReportDoctor>> GetDoctorsAsync(Guid? doctorId, CancellationToken ct = default);

    /// <summary>Returns the working periods of every doctor, or of one.</summary>
    /// <param name="doctorId">Optional doctor filter.</param>
    /// <param name="ct">Cancellation token.</param>
    Task<List<DoctorWorkingPeriod>> GetWorkingPeriodsAsync(Guid? doctorId, CancellationToken ct = default);

    /// <summary>Returns the time off that overlaps a range.</summary>
    /// <param name="from">Range start.</param>
    /// <param name="to">Range end.</param>
    /// <param name="doctorId">Optional doctor filter.</param>
    /// <param name="ct">Cancellation token.</param>
    Task<List<DoctorTimeOff>> GetTimeOffAsync(
        DateTime from, DateTime to, Guid? doctorId, CancellationToken ct = default);

    /// <summary>Returns the oldest appointments in a range that are still waiting for an outcome.</summary>
    /// <param name="from">Range start.</param>
    /// <param name="to">Range end.</param>
    /// <param name="doctorId">Optional doctor filter.</param>
    /// <param name="limit">Maximum number of appointments.</param>
    /// <param name="ct">Cancellation token.</param>
    Task<List<Appointment>> GetUnresolvedAsync(
        DateTime from, DateTime to, Guid? doctorId, int limit, CancellationToken ct = default);
}
