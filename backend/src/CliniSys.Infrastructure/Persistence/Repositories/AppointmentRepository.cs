using CliniSys.Application.Common.Interfaces.Repositories;
using CliniSys.Application.Common.Models;
using CliniSys.Domain.Entities;
using CliniSys.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace CliniSys.Infrastructure.Persistence.Repositories;

internal class AppointmentRepository : Repository<Appointment>, IAppointmentRepository
{
    public AppointmentRepository(AppDbContext context) : base(context) { }

    public async Task<List<Appointment>> GetByDoctorAndDateAsync(
        Guid doctorId, DateOnly date, CancellationToken ct = default)
    {
        var start = date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var end   = date.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc);
        return await _set
            .Where(a => a.DoctorId == doctorId
                     && a.Status != AppointmentStatus.Cancelled
                     && a.StartsAt >= start && a.StartsAt <= end)
            .ToListAsync(ct);
    }

    public async Task<List<Appointment>> GetActiveByDoctorInRangeAsync(
        Guid doctorId, DateTime from, DateTime to, CancellationToken ct = default)
    {
        // Appointments last at most 480 minutes, so any that overlap the range start after this.
        var earliestStart = from.AddMinutes(-480);
        var candidates = await _set
            .Include(a => a.Patient)
            .Where(a => a.DoctorId == doctorId
                     && (a.Status == AppointmentStatus.Scheduled || a.Status == AppointmentStatus.Confirmed
                         || a.Status == AppointmentStatus.Arrived || a.Status == AppointmentStatus.InProgress)
                     && a.StartsAt > earliestStart && a.StartsAt < to)
            .OrderBy(a => a.StartsAt)
            .ToListAsync(ct);
        return candidates.Where(a => a.StartsAt.AddMinutes(a.DurationMinutes) > from).ToList();
    }

    public Task<List<Appointment>> GetInClinicAsync(DateOnly date, Guid? doctorId, CancellationToken ct = default)
    {
        var start = date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var end   = start.AddDays(1);
        return _set.AsNoTracking()
            .Include(a => a.Patient)
            .Include(a => a.Doctor).ThenInclude(d => d.User)
            .Include(a => a.AppointmentType)
            .Where(a => (a.Status == AppointmentStatus.Arrived || a.Status == AppointmentStatus.InProgress)
                     && a.StartsAt >= start && a.StartsAt < end
                     && (doctorId == null || a.DoctorId == doctorId))
            .OrderBy(a => a.StartsAt).ThenBy(a => a.ArrivedAt)
            .ToListAsync(ct);
    }

    public async Task<PagedResult<Appointment>> GetPagedAsync(
        Guid? doctorId, Guid? patientId, DateOnly? date,
        DateTime? startDate, DateTime? endDate, AppointmentStatus? status, Guid? appointmentTypeId,
        int page, int pageSize, CancellationToken ct = default)
    {
        var query = _set
            .Include(a => a.Patient)
            .Include(a => a.Doctor).ThenInclude(d => d.User)
            .Include(a => a.AppointmentType)
            .AsQueryable();

        if (doctorId.HasValue)  query = query.Where(a => a.DoctorId  == doctorId);
        if (patientId.HasValue) query = query.Where(a => a.PatientId == patientId);
        if (status.HasValue)    query = query.Where(a => a.Status    == status);
        if (appointmentTypeId.HasValue) query = query.Where(a => a.AppointmentTypeId == appointmentTypeId);

        if (startDate.HasValue && endDate.HasValue)
        {
            query = query.Where(a => a.StartsAt >= startDate && a.StartsAt <= endDate);
            var all = await query.OrderBy(a => a.StartsAt).ToListAsync(ct);
            return new PagedResult<Appointment>(all, 1, all.Count, all.Count, 1);
        }

        if (date.HasValue)
        {
            var s = date.Value.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            var e = date.Value.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc);
            query = query.Where(a => a.StartsAt >= s && a.StartsAt <= e);
        }

        var total = await query.CountAsync(ct);
        var items = await query.OrderBy(a => a.StartsAt)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);

        return new PagedResult<Appointment>(items, page, pageSize, total,
            (int)Math.Ceiling(total / (double)pageSize));
    }
}
