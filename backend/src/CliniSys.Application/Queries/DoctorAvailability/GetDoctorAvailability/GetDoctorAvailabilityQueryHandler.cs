using System.Globalization;
using CliniSys.Application.Common.Exceptions;
using CliniSys.Application.Common.Interfaces;
using CliniSys.Application.Common.Interfaces.Repositories;
using CliniSys.Application.Common.Models;
using CliniSys.Application.Common.Scheduling;

namespace CliniSys.Application.Queries.DoctorAvailability.GetDoctorAvailability;

/// <summary>A doctor's time off.</summary>
/// <param name="Id">Time-off identifier.</param>
/// <param name="StartsAt">Start, as yyyy-MM-ddTHH:mm:ss in the clinic's wall-clock time.</param>
/// <param name="EndsAt">End (exclusive), in the same format.</param>
/// <param name="Reason">Optional reason.</param>
public record TimeOffModel(Guid Id, string StartsAt, string EndsAt, string? Reason);

/// <summary>A doctor's availability.</summary>
/// <param name="WorkingPeriods">Weekly periods. Empty when the doctor follows the clinic hours.</param>
/// <param name="TimeOff">Time off overlapping the requested range.</param>
public record DoctorAvailabilityModel(
    IReadOnlyList<WorkingPeriodModel> WorkingPeriods, IReadOnlyList<TimeOffModel> TimeOff);

/// <summary>Handler for <see cref="GetDoctorAvailabilityQuery"/>.</summary>
public class GetDoctorAvailabilityQueryHandler : IQueryHandler<GetDoctorAvailabilityQuery, DoctorAvailabilityModel>
{
    private readonly IDoctorRepository _doctors;
    private readonly IDoctorAvailabilityRepository _availability;

    /// <summary>Initialises the handler.</summary>
    /// <param name="doctors">Doctor repository.</param>
    /// <param name="availability">Doctor availability repository.</param>
    public GetDoctorAvailabilityQueryHandler(IDoctorRepository doctors, IDoctorAvailabilityRepository availability)
    {
        _doctors = doctors; _availability = availability;
    }

    /// <summary>Returns the doctor's schedule and time off.</summary>
    /// <param name="request">Doctor and range.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The doctor's availability.</returns>
    public async Task<DoctorAvailabilityModel> Handle(
        GetDoctorAvailabilityQuery request, CancellationToken cancellationToken)
    {
        _ = await _doctors.GetByIdAsync(request.DoctorId, cancellationToken)
            ?? throw new NotFoundException($"Doctor {request.DoctorId} not found.");

        var periods = await _availability.GetWorkingPeriodsAsync(request.DoctorId, cancellationToken);
        var timeOff = await _availability.GetTimeOffAsync(
            request.DoctorId, request.From, request.To, cancellationToken);

        return new DoctorAvailabilityModel(
            periods.Select(p => new WorkingPeriodModel((int)p.DayOfWeek,
                p.StartTime.ToString("HH:mm", CultureInfo.InvariantCulture),
                p.EndTime.ToString("HH:mm", CultureInfo.InvariantCulture))).ToList(),
            timeOff.Select(t => new TimeOffModel(
                t.Id, t.StartsAt.ToWallClockString(), t.EndsAt.ToWallClockString(), t.Reason)).ToList());
    }
}
