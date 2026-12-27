using System.Globalization;
using CliniSys.Application.Common.Exceptions;
using CliniSys.Application.Common.Interfaces;
using CliniSys.Application.Common.Interfaces.Repositories;
using CliniSys.Domain.Entities;
using MediatR;

namespace CliniSys.Application.Commands.DoctorAvailability.ReplaceWorkingPeriods;

/// <summary>Handler for <see cref="ReplaceWorkingPeriodsCommand"/>.</summary>
public class ReplaceWorkingPeriodsCommandHandler : ICommandHandler<ReplaceWorkingPeriodsCommand, Unit>
{
    private readonly IDoctorRepository _doctors;
    private readonly IDoctorAvailabilityRepository _availability;

    /// <summary>Initialises the handler.</summary>
    /// <param name="doctors">Doctor repository.</param>
    /// <param name="availability">Doctor availability repository.</param>
    public ReplaceWorkingPeriodsCommandHandler(
        IDoctorRepository doctors, IDoctorAvailabilityRepository availability)
    {
        _doctors = doctors; _availability = availability;
    }

    /// <summary>Replaces all the doctor's working periods.</summary>
    /// <param name="request">The new schedule.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns><see cref="Unit.Value"/>.</returns>
    public async Task<Unit> Handle(ReplaceWorkingPeriodsCommand request, CancellationToken cancellationToken)
    {
        _ = await _doctors.GetByIdAsync(request.DoctorId, cancellationToken)
            ?? throw new NotFoundException($"Doctor {request.DoctorId} not found.");

        var periods = request.Periods.Select(p => new DoctorWorkingPeriod
        {
            Id = Guid.NewGuid(),
            DoctorId = request.DoctorId,
            DayOfWeek = (DayOfWeek)p.DayOfWeek,
            StartTime = TimeOnly.ParseExact(p.StartTime, "HH:mm", CultureInfo.InvariantCulture),
            EndTime = TimeOnly.ParseExact(p.EndTime, "HH:mm", CultureInfo.InvariantCulture),
        }).ToList();

        await _availability.ReplaceWorkingPeriodsAsync(request.DoctorId, periods, cancellationToken);
        await _availability.SaveChangesAsync(cancellationToken);
        return Unit.Value;
    }
}
