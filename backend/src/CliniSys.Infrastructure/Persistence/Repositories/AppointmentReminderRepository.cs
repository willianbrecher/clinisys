using CliniSys.Application.Common.Interfaces.Repositories;
using CliniSys.Application.Common.Reminders;
using CliniSys.Domain.Entities;
using CliniSys.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace CliniSys.Infrastructure.Persistence.Repositories;

internal class AppointmentReminderRepository : IAppointmentReminderRepository
{
    private readonly AppDbContext _context;

    public AppointmentReminderRepository(AppDbContext context) => _context = context;

    public Task<int> FailInterruptedAsync(DateTime startedBefore, DateTime utcNow, CancellationToken ct = default) =>
        _context.AppointmentReminders
            .Where(r => r.Status == ReminderStatus.Sending && r.UpdatedAt < startedBefore)
            .ExecuteUpdateAsync(s => s
                .SetProperty(r => r.Status, ReminderStatus.Failed)
                .SetProperty(r => r.Reason, ReminderReason.Interrupted)
                .SetProperty(r => r.UpdatedAt, utcNow), ct);

    public async Task<List<DueReminder>> GetDueAsync(
        DateTime clinicNow, int hoursBefore, DateTime utcNow, int limit, CancellationToken ct = default)
    {
        var windowEnd = clinicNow.AddHours(hoursBefore);
        var added = await _context.Appointments
            .Where(a => (a.Status == AppointmentStatus.Scheduled || a.Status == AppointmentStatus.Confirmed)
                     && a.StartsAt > clinicNow && a.StartsAt <= windowEnd
                     && !_context.AppointmentReminders.Any(
                         r => r.AppointmentId == a.Id && r.ScheduledAt == a.ScheduledAt))
            .OrderBy(a => a.StartsAt).Take(limit)
            .Select(a => new { a.Id, a.StartsAt })
            .ToListAsync(ct);

        var firstWaitOver = utcNow - ReminderRetryPolicy.FirstWait;
        var laterWaitOver = utcNow - ReminderRetryPolicy.LaterWait;
        var retries = await _context.AppointmentReminders
            .Where(r => r.Status == ReminderStatus.Retrying
                     && (r.UpdatedAt <= laterWaitOver || (r.Attempts == 1 && r.UpdatedAt <= firstWaitOver)))
            .Join(_context.Appointments, r => r.AppointmentId, a => a.Id,
                (r, a) => new { r.Id, r.AppointmentId, r.ScheduledAt, r.Attempts, a.StartsAt })
            .OrderBy(x => x.StartsAt).Take(limit)
            .ToListAsync(ct);

        return added.Select(a => (a.StartsAt, Due: new DueReminder(a.Id)))
            .Concat(retries.Select(r => (r.StartsAt,
                Due: new DueReminder(r.AppointmentId, new ReminderRetry(r.Id, r.ScheduledAt, r.Attempts)))))
            .OrderBy(x => x.StartsAt).Take(limit)
            .Select(x => x.Due).ToList();
    }

    public Task<Appointment?> GetAppointmentAsync(Guid appointmentId, CancellationToken ct = default) =>
        _context.Appointments.AsNoTracking()
            .Include(a => a.Patient)
            .Include(a => a.Doctor).ThenInclude(d => d.User)
            .FirstOrDefaultAsync(a => a.Id == appointmentId, ct);

    public async Task<bool> TryAddAsync(AppointmentReminder reminder, CancellationToken ct = default)
    {
        var entry = _context.AppointmentReminders.Add(reminder);
        try
        {
            await _context.SaveChangesAsync(ct);
            return true;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
                                           { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return false;
        }
        finally
        {
            // Left tracked, a failed row would be inserted again by the next save.
            entry.State = EntityState.Detached;
        }
    }

    public async Task<bool> TryStartRetryAsync(ReminderRetry retry, DateTime utcNow, CancellationToken ct = default) =>
        await Waiting(retry).ExecuteUpdateAsync(s => s
            .SetProperty(r => r.Status, ReminderStatus.Sending)
            .SetProperty(r => r.Attempts, r => r.Attempts + 1)
            .SetProperty(r => r.UpdatedAt, utcNow), ct) == 1;

    public async Task<bool> TryCloseRetryAsync(
        ReminderRetry retry, ReminderReason? skipReason, DateTime utcNow, CancellationToken ct = default)
    {
        var status = skipReason is null ? ReminderStatus.Failed : ReminderStatus.Skipped;
        return await Waiting(retry).ExecuteUpdateAsync(s => s
            .SetProperty(r => r.Status, status)
            .SetProperty(r => r.Reason, r => skipReason ?? r.Reason)
            .SetProperty(r => r.UpdatedAt, utcNow), ct) == 1;
    }

    public Task FinishAsync(
        Guid reminderId, ReminderStatus status, ReminderReason? reason, DateTime utcNow, CancellationToken ct = default) =>
        _context.AppointmentReminders.Where(r => r.Id == reminderId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(r => r.Status, status)
                .SetProperty(r => r.Reason, reason)
                .SetProperty(r => r.UpdatedAt, utcNow), ct);

    public async Task<IReadOnlyDictionary<Guid, AppointmentReminder>> GetCurrentAsync(
        IReadOnlyCollection<Guid> appointmentIds, CancellationToken ct = default) =>
        await _context.AppointmentReminders.AsNoTracking()
            .Where(r => appointmentIds.Contains(r.AppointmentId)
                     && _context.Appointments.Any(a => a.Id == r.AppointmentId && a.ScheduledAt == r.ScheduledAt))
            .ToDictionaryAsync(r => r.AppointmentId, ct);

    private IQueryable<AppointmentReminder> Waiting(ReminderRetry retry) =>
        _context.AppointmentReminders.Where(r => r.Id == retry.ReminderId
            && r.Status == ReminderStatus.Retrying && r.Attempts == retry.Attempts);
}
