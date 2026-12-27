using CliniSys.Application.Common.Interfaces;
using CliniSys.Application.Common.Interfaces.Repositories;
using CliniSys.Application.Common.Models;
using CliniSys.Domain.Entities;
using CliniSys.Domain.Enums;
using FluentValidation;

namespace CliniSys.Application.Queries.Appointments.GetAppointments;

/// <summary>Appointment response model.</summary>
/// <param name="Id">Appointment identifier.</param>
/// <param name="PatientId">Patient identifier.</param>
/// <param name="PatientName">Patient full name.</param>
/// <param name="DoctorId">Doctor identifier.</param>
/// <param name="DoctorName">Doctor full name.</param>
/// <param name="StartsAt">Start time in the clinic's wall-clock time.</param>
/// <param name="DurationMinutes">Duration in minutes.</param>
/// <param name="Status">Current status.</param>
/// <param name="Notes">Optional notes.</param>
/// <param name="CreatedAt">UTC creation timestamp.</param>
/// <param name="AppointmentTypeId">Appointment type identifier, if any.</param>
/// <param name="AppointmentTypeName">Appointment type name, if any.</param>
/// <param name="AppointmentTypeColor">Appointment type color in #RRGGBB format, if any.</param>
/// <param name="ReminderStatus">State of the reminder for the current time, once processed.</param>
/// <param name="ReminderReason">Why the reminder was skipped or failed, if so.</param>
/// <param name="ReminderUpdatedAt">UTC instant of the reminder's last change.</param>
/// <param name="ArrivedAt">UTC instant of the check-in, if any.</param>
/// <param name="VisitStartedAt">UTC instant when the visit started, if recorded.</param>
/// <param name="VisitEndedAt">UTC instant when the visit ended, if recorded.</param>
public record AppointmentModel(
    Guid Id, Guid PatientId, string PatientName,
    Guid DoctorId, string DoctorName,
    DateTime StartsAt, int DurationMinutes,
    AppointmentStatus Status, string? Notes, DateTime CreatedAt,
    Guid? AppointmentTypeId, string? AppointmentTypeName, string? AppointmentTypeColor,
    ReminderStatus? ReminderStatus, ReminderReason? ReminderReason, DateTime? ReminderUpdatedAt,
    DateTime? ArrivedAt, DateTime? VisitStartedAt, DateTime? VisitEndedAt);

/// <summary>Handler for <see cref="GetAppointmentsQuery"/>.</summary>
public class GetAppointmentsQueryHandler : IQueryHandler<GetAppointmentsQuery, PagedResult<AppointmentModel>>
{
    private readonly IAppointmentRepository _repo;
    private readonly IAppointmentReminderRepository _reminders;
    /// <summary>Initialises the handler.</summary>
    /// <param name="repo">Appointment repository.</param>
    /// <param name="reminders">Reminder repository.</param>
    public GetAppointmentsQueryHandler(IAppointmentRepository repo, IAppointmentReminderRepository reminders)
    {
        _repo = repo; _reminders = reminders;
    }

    /// <summary>Returns paginated or date-range appointments.</summary>
    /// <param name="request">Query filters.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Paginated appointment list.</returns>
    public async Task<PagedResult<AppointmentModel>> Handle(
        GetAppointmentsQuery request, CancellationToken cancellationToken)
    {
        if (request.PageSize > 500) throw new ValidationException("PageSize cannot exceed 500.");

        var paged = await _repo.GetPagedAsync(
            request.DoctorId, request.PatientId, request.Date,
            request.StartDate, request.EndDate, request.Status, request.AppointmentTypeId,
            request.Page, request.PageSize, cancellationToken);

        var reminders = await _reminders.GetCurrentAsync(paged.Items.Select(a => a.Id).ToList(), cancellationToken);

        var items = paged.Items.Select(a => ToModel(a, reminders.GetValueOrDefault(a.Id))).ToList();

        return new PagedResult<AppointmentModel>(items, paged.Page, paged.PageSize, paged.TotalCount, paged.TotalPages);
    }

    internal static AppointmentModel ToModel(Appointment a, AppointmentReminder? reminder) => new(
        a.Id, a.PatientId, a.Patient.FullName,
        a.DoctorId, a.Doctor.User.FullName,
        // Stored wall-clock times are tagged Utc for Npgsql; keeping the tag would serialize a "Z"
        // and make browsers shift the time.
        DateTime.SpecifyKind(a.StartsAt, DateTimeKind.Unspecified),
        a.DurationMinutes, a.Status, a.Notes, a.CreatedAt,
        a.AppointmentTypeId, a.AppointmentType?.Name, a.AppointmentType?.Color,
        reminder?.Status, reminder?.Reason, reminder?.UpdatedAt,
        a.ArrivedAt, a.VisitStartedAt, a.VisitEndedAt);
}
