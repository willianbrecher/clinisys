using CliniSys.Application.Common.Exceptions;
using CliniSys.Application.Common.Interfaces;
using CliniSys.Application.Common.Interfaces.Repositories;
using CliniSys.Domain.Entities;

namespace CliniSys.Application.Commands.AppointmentTypes.CreateAppointmentType;

/// <summary>Handler for <see cref="CreateAppointmentTypeCommand"/>.</summary>
public class CreateAppointmentTypeCommandHandler : ICommandHandler<CreateAppointmentTypeCommand, Guid>
{
    private readonly IAppointmentTypeRepository _types;
    /// <summary>Initialises the handler.</summary>
    /// <param name="types">Appointment type repository.</param>
    public CreateAppointmentTypeCommandHandler(IAppointmentTypeRepository types) => _types = types;

    /// <summary>Creates the type if its name is free.</summary>
    /// <param name="request">Appointment type data.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The new type's <see cref="Guid"/>.</returns>
    public async Task<Guid> Handle(CreateAppointmentTypeCommand request, CancellationToken cancellationToken)
    {
        var name = request.Name.Trim();
        if (await _types.NameExistsAsync(name, excludeId: null, cancellationToken))
            throw new ConflictException("An appointment type with that name already exists.");

        var type = new AppointmentType
        {
            Id = Guid.NewGuid(), Name = name,
            DefaultDurationMinutes = request.DefaultDurationMinutes, Color = request.Color
        };
        await _types.AddAsync(type, cancellationToken);
        await _types.SaveChangesAsync(cancellationToken);
        return type.Id;
    }
}
