using CliniSys.Application.Common.Interfaces.Repositories;
using CliniSys.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CliniSys.Infrastructure.Persistence.Repositories;

internal class AppointmentTypeRepository : Repository<AppointmentType>, IAppointmentTypeRepository
{
    public AppointmentTypeRepository(AppDbContext context) : base(context) { }

    public Task<List<AppointmentType>> GetAllAsync(bool includeInactive, CancellationToken ct = default) =>
        _set.Where(t => includeInactive || t.IsActive).OrderBy(t => t.Name).ToListAsync(ct);

    // Not ILike, which would treat "%" and "_" in a name as wildcards.
    public Task<bool> NameExistsAsync(string name, Guid? excludeId, CancellationToken ct = default) =>
        _set.AnyAsync(t => t.Id != excludeId && t.Name.ToLower() == name.ToLower(), ct);
}
