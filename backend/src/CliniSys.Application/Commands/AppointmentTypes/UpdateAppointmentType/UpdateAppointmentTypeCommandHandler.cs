using CliniSys.Application.Common.Exceptions;
using CliniSys.Application.Common.Interfaces;
using CliniSys.Application.Common.Interfaces.Repositories;
using MediatR;

namespace CliniSys.Application.Commands.AppointmentTypes.UpdateAppointmentType;

/// <summary>Handler for <see cref="UpdateAppointmentTypeCommand"/>.</summary>
public class UpdateAppointmentTypeCommandHandler : ICommandHandler<UpdateAppointmentTypeCommand, Unit>
{
    private readonly IAppointmentTypeRepository _types;
    /// <summary>Initialises the handler.</summary>
    /// <param name="types">Appointment type repository.</param>
    public UpdateAppointmentTypeCommandHandler(IAppointmentTypeRepository types) => _types = types;

    /// <summary>Replaces the type's details if its name is free.</summary>
    /// <param name="request">Appointment type data.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns><see cref="Unit.Value"/>.</returns>
    public async Task<Unit> Handle(UpdateAppointmentTypeCommand request, CancellationToken cancellationToken)
    {
        var type = await _types.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException($"Appointment type {request.Id} not found.");

        var name = request.Name.Trim();
        if (await _types.NameExistsAsync(name, excludeId: type.Id, cancellationToken))
            throw new ConflictException("An appointment type with that name already exists.");

        type.Name = name;
        type.DefaultDurationMinutes = request.DefaultDurationMinutes;
        type.Color = request.Color;
        type.IsActive = request.IsActive;
        _types.Update(type);
        await _types.SaveChangesAsync(cancellationToken);
        return Unit.Value;
    }
}
