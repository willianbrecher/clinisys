using CliniSys.Application.Common.Exceptions;
using CliniSys.Application.Common.Interfaces;
using CliniSys.Application.Common.Interfaces.Repositories;
using CliniSys.Application.Common.Scheduling;
using CliniSys.Application.Queries.Appointments.GetAppointments;
using CliniSys.Domain.Entities;
using CliniSys.Domain.Enums;
using FluentValidation;
using FluentValidation.Results;

namespace CliniSys.Application.Queries.Reports.GetAppointmentReport;

/// <summary>Handler for <see cref="GetAppointmentReportQuery"/>.</summary>
public class GetAppointmentReportQueryHandler : IQueryHandler<GetAppointmentReportQuery, AppointmentReportModel>
{
    private const int MaxUnresolved = 50;

    private readonly IReportRepository _reports;
    private readonly IAppointmentReminderRepository _reminders;
    private readonly IClinicSettingsRepository _settings;
    private readonly IClinicClock _clock;

    /// <summary>Initialises the handler.</summary>
    /// <param name="reports">Report repository.</param>
    /// <param name="reminders">Reminder repository.</param>
    /// <param name="settings">Clinic settings repository.</param>
    /// <param name="clock">Clinic clock.</param>
    public GetAppointmentReportQueryHandler(
        IReportRepository reports, IAppointmentReminderRepository reminders,
        IClinicSettingsRepository settings, IClinicClock clock)
    {
        _reports = reports; _reminders = reminders; _settings = settings; _clock = clock;
    }

    /// <summary>Returns the report of a period.</summary>
    /// <param name="request">Period and doctor filter.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The report.</returns>
    public async Task<AppointmentReportModel> Handle(
        GetAppointmentReportQuery request, CancellationToken cancellationToken)
    {
        var (from, to, doctorId) = (request.From!.Value, request.To!.Value, request.DoctorId);
        if (to >= DateOnly.FromDateTime(await _clock.GetLocalNowAsync(cancellationToken)))
            throw new ValidationException([new ValidationFailure(nameof(request.To), "The period must end before today.")]);

        var doctors = await _reports.GetDoctorsAsync(doctorId, cancellationToken);
        if (doctorId is not null && doctors.Count == 0)
            throw new NotFoundException($"Doctor {doctorId} not found.");

        // Tagged Utc because Npgsql only accepts that kind; the values are the clinic's wall-clock time.
        var start = from.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var end = to.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var appointments = (await _reports.GetAppointmentsAsync(start, end, doctorId, cancellationToken))
            .ToLookup(a => a.DoctorId);
        var periods = (await _reports.GetWorkingPeriodsAsync(doctorId, cancellationToken)).ToLookup(p => p.DoctorId);
        var timeOff = (await _reports.GetTimeOffAsync(start, end, doctorId, cancellationToken)).ToLookup(t => t.DoctorId);

        var clinic = await _settings.GetSingletonAsync(cancellationToken);
        var opening = new OpeningHours(
            clinic.OpenDays.Split(',').Select(d => (DayOfWeek)int.Parse(d)).ToHashSet(), clinic.OpenTime, clinic.CloseTime);

        var rows = doctors
            .Where(d => doctorId is not null || appointments.Contains(d.Id) || (d.IsActive && d.FirstAppointmentAt < end))
            .Select(d => new DoctorReportModel(d.Id, d.FullName, Summarize(
                appointments[d.Id].ToList(), GetAvailable(d, from, to, opening, periods[d.Id].ToList(), timeOff[d.Id].ToList()))))
            .ToList();

        var unresolved = await _reports.GetUnresolvedAsync(start, end, doctorId, MaxUnresolved, cancellationToken);
        var reminders = await _reminders.GetCurrentAsync(unresolved.Select(a => a.Id).ToList(), cancellationToken);

        return new AppointmentReportModel(from, to, Sum(rows.Select(r => r.Figures).ToList()), rows,
            unresolved.Select(a => GetAppointmentsQueryHandler.ToModel(a, reminders.GetValueOrDefault(a.Id))).ToList());
    }

    private static List<TimeSlot> GetAvailable(
        ReportDoctor doctor, DateOnly from, DateOnly to, OpeningHours opening,
        List<DoctorWorkingPeriod> periods, List<DoctorTimeOff> timeOff)
    {
        // Neither the day an inactive doctor left nor the day a doctor joined is recorded.
        if (!doctor.IsActive || doctor.FirstAppointmentAt is not { } first) return [];
        var firstDate = DateOnly.FromDateTime(first);
        return OccupancyCalculator.GetAvailable(firstDate > from ? firstDate : from, to, opening, periods, timeOff);
    }

    private static ReportFiguresModel Summarize(List<ReportAppointment> appointments, List<TimeSlot> available)
    {
        var booked = appointments.Where(a => a.Status != AppointmentStatus.Cancelled)
            .Select(a => new TimeSlot(a.StartsAt, a.StartsAt.AddMinutes(a.DurationMinutes))).ToList();
        int Count(AppointmentStatus status) => appointments.Count(a => a.Status == status);
        var (completed, noShow, cancelled) = (
            Count(AppointmentStatus.Completed), Count(AppointmentStatus.NoShow), Count(AppointmentStatus.Cancelled));

        return new ReportFiguresModel(
            completed, noShow, cancelled, appointments.Count - completed - noShow - cancelled,
            OccupancyCalculator.CountMinutes(booked), OccupancyCalculator.CountMinutes(available.Concat(booked)));
    }

    private static ReportFiguresModel Sum(List<ReportFiguresModel> figures) => new(
        figures.Sum(f => f.Completed), figures.Sum(f => f.NoShow), figures.Sum(f => f.Cancelled),
        figures.Sum(f => f.Unresolved), figures.Sum(f => f.BookedMinutes), figures.Sum(f => f.AvailableMinutes));
}
