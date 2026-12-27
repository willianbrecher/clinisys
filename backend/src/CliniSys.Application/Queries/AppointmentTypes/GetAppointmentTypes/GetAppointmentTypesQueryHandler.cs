using CliniSys.Application.Common.Interfaces;
using CliniSys.Application.Common.Interfaces.Repositories;

namespace CliniSys.Application.Queries.AppointmentTypes.GetAppointmentTypes;

/// <summary>Appointment type response model.</summary>
/// <param name="Id">Appointment type identifier.</param>
/// <param name="Name">Name.</param>
/// <param name="DefaultDurationMinutes">Duration suggested when booking, in minutes.</param>
/// <param name="Color">Color in #RRGGBB format.</param>
/// <param name="IsActive">Whether it can be assigned to appointments.</param>
public record AppointmentTypeModel(Guid Id, string Name, int DefaultDurationMinutes, string Color, bool IsActive);

/// <summary>Handler for <see cref="GetAppointmentTypesQuery"/>.</summary>
public class GetAppointmentTypesQueryHandler
    : IQueryHandler<GetAppointmentTypesQuery, IReadOnlyList<AppointmentTypeModel>>
{
    private readonly IAppointmentTypeRepository _types;
    /// <summary>Initialises the handler.</summary>
    /// <param name="types">Appointment type repository.</param>
    public GetAppointmentTypesQueryHandler(IAppointmentTypeRepository types) => _types = types;

    /// <summary>Returns the types ordered by name.</summary>
    /// <param name="request">Query filters.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The appointment types.</returns>
    public async Task<IReadOnlyList<AppointmentTypeModel>> Handle(
        GetAppointmentTypesQuery request, CancellationToken cancellationToken)
    {
        var types = await _types.GetAllAsync(request.IncludeInactive, cancellationToken);
        return types.Select(t => new AppointmentTypeModel(
            t.Id, t.Name, t.DefaultDurationMinutes, t.Color, t.IsActive)).ToList();
    }
}
