using CliniSys.Application.Common.Interfaces.Repositories;
using CliniSys.Domain.Entities;
using CliniSys.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace CliniSys.Infrastructure.Persistence.Repositories;

internal class ReportRepository : IReportRepository
{
    private readonly AppDbContext _context;

    public ReportRepository(AppDbContext context) => _context = context;

    public Task<List<ReportAppointment>> GetAppointmentsAsync(
        DateTime from, DateTime to, Guid? doctorId, CancellationToken ct = default) =>
        InRange(from, to, doctorId)
            .Select(a => new ReportAppointment(a.DoctorId, a.StartsAt, a.DurationMinutes, a.Status))
            .ToListAsync(ct);

    public Task<List<ReportDoctor>> GetDoctorsAsync(Guid? doctorId, CancellationToken ct = default) =>
        _context.Doctors
            .Where(d => doctorId == null || d.Id == doctorId)
            .OrderBy(d => d.User.FullName).ThenBy(d => d.Id)
            .Select(d => new ReportDoctor(d.Id, d.User.FullName, d.IsActive,
                _context.Appointments.Where(a => a.DoctorId == d.Id).Min(a => (DateTime?)a.StartsAt)))
            .ToListAsync(ct);

    public Task<List<DoctorWorkingPeriod>> GetWorkingPeriodsAsync(Guid? doctorId, CancellationToken ct = default) =>
        _context.DoctorWorkingPeriods.AsNoTracking()
            .Where(p => doctorId == null || p.DoctorId == doctorId)
            .ToListAsync(ct);

    public Task<List<DoctorTimeOff>> GetTimeOffAsync(
        DateTime from, DateTime to, Guid? doctorId, CancellationToken ct = default) =>
        _context.DoctorTimeOff.AsNoTracking()
            .Where(t => t.StartsAt < to && t.EndsAt > from && (doctorId == null || t.DoctorId == doctorId))
            .ToListAsync(ct);

    public Task<List<Appointment>> GetUnresolvedAsync(
        DateTime from, DateTime to, Guid? doctorId, int limit, CancellationToken ct = default) =>
        InRange(from, to, doctorId)
            .Include(a => a.Patient)
            .Include(a => a.Doctor).ThenInclude(d => d.User)
            .Include(a => a.AppointmentType)
            .Where(a => a.Status != AppointmentStatus.Completed
                     && a.Status != AppointmentStatus.NoShow
                     && a.Status != AppointmentStatus.Cancelled)
            .OrderBy(a => a.StartsAt).ThenBy(a => a.Id)
            .Take(limit)
            .ToListAsync(ct);

    private IQueryable<Appointment> InRange(DateTime from, DateTime to, Guid? doctorId) =>
        _context.Appointments.AsNoTracking()
            .Where(a => a.StartsAt >= from && a.StartsAt < to && (doctorId == null || a.DoctorId == doctorId));
}
