using CliniSys.Application.Common.Exceptions;
using CliniSys.Application.Common.Interfaces;
using CliniSys.Application.Common.Interfaces.Repositories;
using MediatR;

namespace CliniSys.Application.Commands.DoctorAvailability.DeleteTimeOff;

/// <summary>Handler for <see cref="DeleteTimeOffCommand"/>.</summary>
public class DeleteTimeOffCommandHandler : ICommandHandler<DeleteTimeOffCommand, Unit>
{
    private readonly IDoctorAvailabilityRepository _availability;
    /// <summary>Initialises the handler.</summary>
    /// <param name="availability">Doctor availability repository.</param>
    public DeleteTimeOffCommandHandler(IDoctorAvailabilityRepository availability) => _availability = availability;

    /// <summary>Deletes the entry if it belongs to the doctor.</summary>
    /// <param name="request">The entry to delete.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns><see cref="Unit.Value"/>.</returns>
    public async Task<Unit> Handle(DeleteTimeOffCommand request, CancellationToken cancellationToken)
    {
        var timeOff = await _availability.GetTimeOffByIdAsync(request.DoctorId, request.Id, cancellationToken)
            ?? throw new NotFoundException($"Time off {request.Id} not found.");

        _availability.RemoveTimeOff(timeOff);
        await _availability.SaveChangesAsync(cancellationToken);
        return Unit.Value;
    }
}
