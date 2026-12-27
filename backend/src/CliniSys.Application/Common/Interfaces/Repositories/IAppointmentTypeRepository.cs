using CliniSys.Domain.Entities;

namespace CliniSys.Application.Common.Interfaces.Repositories;

/// <summary>Repository for <see cref="AppointmentType"/> records.</summary>
public interface IAppointmentTypeRepository : IRepository<AppointmentType>
{
    /// <summary>Returns the types ordered by name.</summary>
    /// <param name="includeInactive">Whether to include inactive types.</param>
    /// <param name="ct">Cancellation token.</param>
    Task<List<AppointmentType>> GetAllAsync(bool includeInactive, CancellationToken ct = default);

    /// <summary>Returns whether a type, active or not, already uses a name. Ignores case.</summary>
    /// <param name="name">Name to look for.</param>
    /// <param name="excludeId">Type to leave out of the search.</param>
    /// <param name="ct">Cancellation token.</param>
    Task<bool> NameExistsAsync(string name, Guid? excludeId, CancellationToken ct = default);
}
