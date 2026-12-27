using CliniSys.Application.Common.Interfaces.Repositories;
using CliniSys.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CliniSys.Infrastructure.Persistence.Repositories;

internal class DoctorAvailabilityRepository : IDoctorAvailabilityRepository
{
    private readonly AppDbContext _context;

    public DoctorAvailabilityRepository(AppDbContext context) => _context = context;

    public Task<List<DoctorWorkingPeriod>> GetWorkingPeriodsAsync(Guid doctorId, CancellationToken ct = default) =>
        _context.DoctorWorkingPeriods
            .Where(p => p.DoctorId == doctorId)
            .OrderBy(p => p.DayOfWeek).ThenBy(p => p.StartTime)
            .ToListAsync(ct);

    public async Task ReplaceWorkingPeriodsAsync(
        Guid doctorId, IEnumerable<DoctorWorkingPeriod> periods, CancellationToken ct = default)
    {
        _context.DoctorWorkingPeriods.RemoveRange(await GetWorkingPeriodsAsync(doctorId, ct));
        await _context.DoctorWorkingPeriods.AddRangeAsync(periods, ct);
    }

    public Task<List<DoctorTimeOff>> GetTimeOffAsync(
        Guid doctorId, DateTime from, DateTime to, CancellationToken ct = default) =>
        _context.DoctorTimeOff
            .Where(t => t.DoctorId == doctorId && t.StartsAt < to && t.EndsAt > from)
            .OrderBy(t => t.StartsAt)
            .ToListAsync(ct);

    public Task<DoctorTimeOff?> GetTimeOffByIdAsync(Guid doctorId, Guid id, CancellationToken ct = default) =>
        _context.DoctorTimeOff.FirstOrDefaultAsync(t => t.DoctorId == doctorId && t.Id == id, ct);

    public async Task AddTimeOffAsync(DoctorTimeOff timeOff, CancellationToken ct = default) =>
        await _context.DoctorTimeOff.AddAsync(timeOff, ct);

    public void RemoveTimeOff(DoctorTimeOff timeOff) => _context.DoctorTimeOff.Remove(timeOff);

    public Task<int> SaveChangesAsync(CancellationToken ct = default) => _context.SaveChangesAsync(ct);
}
