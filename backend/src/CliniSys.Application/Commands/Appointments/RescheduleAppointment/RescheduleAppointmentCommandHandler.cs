using CliniSys.Application.Common.Exceptions;
using CliniSys.Application.Common.Interfaces;
using CliniSys.Application.Common.Interfaces.Repositories;
using CliniSys.Application.Common.Scheduling;
using CliniSys.Domain.Enums;
using MediatR;

namespace CliniSys.Application.Commands.Appointments.RescheduleAppointment;

/// <summary>Handler for <see cref="RescheduleAppointmentCommand"/>.</summary>
public class RescheduleAppointmentCommandHandler : ICommandHandler<RescheduleAppointmentCommand, Unit>
{
    private readonly IAppointmentRepository _appointments;
    private readonly IClinicSettingsRepository _settings;
    private readonly IDoctorAvailabilityRepository _availability;
    private readonly IAppointmentTypeRepository _types;
    private readonly TimeProvider _time;

    /// <summary>Initialises the handler.</summary>
    /// <param name="appointments">Appointment repository.</param>
    /// <param name="settings">Clinic settings repository.</param>
    /// <param name="availability">Doctor availability repository.</param>
    /// <param name="types">Appointment type repository.</param>
    /// <param name="time">Source of the current instant.</param>
    public RescheduleAppointmentCommandHandler(
        IAppointmentRepository appointments, IClinicSettingsRepository settings,
        IDoctorAvailabilityRepository availability, IAppointmentTypeRepository types, TimeProvider time)
    {
        _appointments = appointments; _settings = settings; _availability = availability; _types = types;
        _time = time;
    }

    /// <summary>Validates open hours, doctor availability, overlap (excluding self) and any new type, then updates StartsAt, Duration, Notes and type.</summary>
    /// <param name="request">Reschedule data.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns><see cref="Unit.Value"/>.</returns>
    public async Task<Unit> Handle(RescheduleAppointmentCommand request, CancellationToken cancellationToken)
    {
        var appointment = await _appointments.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException($"Appointment {request.Id} not found.");

        if (appointment.Status is AppointmentStatus.Completed or AppointmentStatus.Cancelled)
            throw new ConflictException("Cannot reschedule a completed or cancelled appointment.");
        if (appointment.Status is AppointmentStatus.Arrived or AppointmentStatus.InProgress
            && appointment.StartsAt != request.StartsAt)
            throw new ConflictException("The patient has already arrived. Undo the check-in to change the time.");

        var clinic = await _settings.GetSingletonAsync(cancellationToken);
        var day = (int)request.StartsAt.DayOfWeek;
        var openDays = clinic.OpenDays.Split(',').Select(int.Parse).ToHashSet();
        if (!openDays.Contains(day))
            throw new ConflictException("The clinic is not open on that day.");

        var startTime = TimeOnly.FromDateTime(request.StartsAt);
        // Compared as DateTime because TimeOnly.AddMinutes wraps at midnight.
        var closesAt  = request.StartsAt.Date.Add(clinic.CloseTime.ToTimeSpan());
        if (startTime < clinic.OpenTime || request.StartsAt.AddMinutes(request.DurationMinutes) > closesAt)
            throw new ConflictException("The appointment falls outside clinic open hours.");

        var periods = await _availability.GetWorkingPeriodsAsync(appointment.DoctorId, cancellationToken);
        var timeOff = await _availability.GetTimeOffAsync(
            appointment.DoctorId, request.StartsAt, request.StartsAt.AddMinutes(request.DurationMinutes), cancellationToken);
        DoctorAvailabilityPolicy.EnsureAvailable(request.StartsAt, request.DurationMinutes, periods, timeOff);

        var date     = DateOnly.FromDateTime(request.StartsAt);
        var existing = await _appointments.GetByDoctorAndDateAsync(appointment.DoctorId, date, cancellationToken);
        var endsAt   = request.StartsAt.AddMinutes(request.DurationMinutes);
        var conflict = existing.FirstOrDefault(a =>
            a.Id != request.Id &&
            a.Status != AppointmentStatus.Cancelled &&
            request.StartsAt < a.StartsAt.AddMinutes(a.DurationMinutes) &&
            endsAt > a.StartsAt);
        if (conflict is not null)
            throw new ConflictException("The doctor already has an appointment at that time.");

        if (request.AppointmentTypeId is { } typeId && typeId != appointment.AppointmentTypeId)
            await _types.EnsureAssignableAsync(typeId, cancellationToken);

        if (appointment.StartsAt != request.StartsAt)
            appointment.ScheduledAt = _time.GetUtcNow().UtcDateTime;
        appointment.StartsAt          = request.StartsAt;
        appointment.DurationMinutes   = request.DurationMinutes;
        appointment.Notes             = request.Notes ?? appointment.Notes;
        appointment.AppointmentTypeId = request.AppointmentTypeId;
        _appointments.Update(appointment);
        await _appointments.SaveChangesAsync(cancellationToken);
        return Unit.Value;
    }
}
