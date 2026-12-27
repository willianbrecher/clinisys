using CliniSys.Application.Common.Exceptions;
using CliniSys.Application.Common.Interfaces;
using CliniSys.Application.Common.Interfaces.Repositories;
using CliniSys.Domain.Entities;

namespace CliniSys.Application.Commands.DoctorAvailability.CreateTimeOff;

/// <summary>Handler for <see cref="CreateTimeOffCommand"/>.</summary>
public class CreateTimeOffCommandHandler : ICommandHandler<CreateTimeOffCommand, Guid>
{
    private readonly IDoctorRepository _doctors;
    private readonly IDoctorAvailabilityRepository _availability;

    /// <summary>Initialises the handler.</summary>
    /// <param name="doctors">Doctor repository.</param>
    /// <param name="availability">Doctor availability repository.</param>
    public CreateTimeOffCommandHandler(IDoctorRepository doctors, IDoctorAvailabilityRepository availability)
    {
        _doctors = doctors; _availability = availability;
    }

    /// <summary>Registers the time off. Existing appointments are left unchanged.</summary>
    /// <param name="request">Time-off data.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The new entry's <see cref="Guid"/>.</returns>
    public async Task<Guid> Handle(CreateTimeOffCommand request, CancellationToken cancellationToken)
    {
        _ = await _doctors.GetByIdAsync(request.DoctorId, cancellationToken)
            ?? throw new NotFoundException($"Doctor {request.DoctorId} not found.");

        var timeOff = new DoctorTimeOff
        {
            Id = Guid.NewGuid(), DoctorId = request.DoctorId,
            StartsAt = request.StartsAt, EndsAt = request.EndsAt, Reason = request.Reason
        };
        await _availability.AddTimeOffAsync(timeOff, cancellationToken);
        await _availability.SaveChangesAsync(cancellationToken);
        return timeOff.Id;
    }
}
