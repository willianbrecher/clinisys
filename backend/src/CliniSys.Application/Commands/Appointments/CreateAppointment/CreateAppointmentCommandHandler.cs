using CliniSys.Application.Common.Exceptions;
using CliniSys.Application.Common.Interfaces;
using CliniSys.Application.Common.Interfaces.Repositories;
using CliniSys.Application.Common.Scheduling;
using CliniSys.Domain.Entities;
using CliniSys.Domain.Enums;

namespace CliniSys.Application.Commands.Appointments.CreateAppointment;

/// <summary>Handler for <see cref="CreateAppointmentCommand"/>.</summary>
public class CreateAppointmentCommandHandler : ICommandHandler<CreateAppointmentCommand, Guid>
{
    private readonly IAppointmentRepository _appointments;
    private readonly IClinicSettingsRepository _settings;
    private readonly IDoctorAvailabilityRepository _availability;
    private readonly IAppointmentTypeRepository _types;
    private readonly TimeProvider _time;

    /// <summary>Initialises the handler.</summary>
    /// <param name="appointments">Appointment repository.</param>
    /// <param name="settings">Clinic settings repository for open hours validation.</param>
    /// <param name="availability">Doctor availability repository.</param>
    /// <param name="types">Appointment type repository.</param>
    /// <param name="time">Source of the current instant.</param>
    public CreateAppointmentCommandHandler(
        IAppointmentRepository appointments, IClinicSettingsRepository settings,
        IDoctorAvailabilityRepository availability, IAppointmentTypeRepository types, TimeProvider time)
    {
        _appointments = appointments; _settings = settings; _availability = availability; _types = types;
        _time = time;
    }

    /// <summary>Validates open hours, doctor availability, overlap and type, then creates the appointment.</summary>
    /// <param name="request">Appointment data.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The new appointment's <see cref="Guid"/>.</returns>
    public async Task<Guid> Handle(CreateAppointmentCommand request, CancellationToken cancellationToken)
    {
        var clinic = await _settings.GetSingletonAsync(cancellationToken);
        ValidateOpenHours(request.StartsAt, request.DurationMinutes, clinic);

        var periods = await _availability.GetWorkingPeriodsAsync(request.DoctorId, cancellationToken);
        var timeOff = await _availability.GetTimeOffAsync(
            request.DoctorId, request.StartsAt, request.StartsAt.AddMinutes(request.DurationMinutes), cancellationToken);
        DoctorAvailabilityPolicy.EnsureAvailable(request.StartsAt, request.DurationMinutes, periods, timeOff);

        var date = DateOnly.FromDateTime(request.StartsAt);
        var existing = await _appointments.GetByDoctorAndDateAsync(request.DoctorId, date, cancellationToken);
        CheckOverlap(request.StartsAt, request.DurationMinutes, existing, excludeId: null);

        if (request.AppointmentTypeId is { } typeId)
            await _types.EnsureAssignableAsync(typeId, cancellationToken);

        var appointment = new Appointment
        {
            Id = Guid.NewGuid(), PatientId = request.PatientId, DoctorId = request.DoctorId,
            StartsAt = request.StartsAt, ScheduledAt = _time.GetUtcNow().UtcDateTime,
            DurationMinutes = request.DurationMinutes, Notes = request.Notes,
            AppointmentTypeId = request.AppointmentTypeId
        };
        await _appointments.AddAsync(appointment, cancellationToken);
        await _appointments.SaveChangesAsync(cancellationToken);
        return appointment.Id;
    }

    private static void ValidateOpenHours(DateTime startsAt, int durationMinutes, Domain.Entities.ClinicSettings clinic)
    {
        var day = (int)startsAt.DayOfWeek;
        var openDays = clinic.OpenDays.Split(',').Select(int.Parse).ToHashSet();
        if (!openDays.Contains(day))
            throw new ConflictException("The clinic is not open on that day.");

        var startTime = TimeOnly.FromDateTime(startsAt);
        // Compared as DateTime because TimeOnly.AddMinutes wraps at midnight.
        var closesAt  = startsAt.Date.Add(clinic.CloseTime.ToTimeSpan());
        if (startTime < clinic.OpenTime || startsAt.AddMinutes(durationMinutes) > closesAt)
            throw new ConflictException("The appointment falls outside clinic open hours.");
    }

    private static void CheckOverlap(DateTime startsAt, int durationMinutes,
        List<Appointment> existing, Guid? excludeId)
    {
        var endsAt = startsAt.AddMinutes(durationMinutes);
        var conflict = existing.FirstOrDefault(a =>
            a.Id != excludeId &&
            a.Status != AppointmentStatus.Cancelled &&
            startsAt < a.StartsAt.AddMinutes(a.DurationMinutes) &&
            endsAt   > a.StartsAt);
        if (conflict is not null)
            throw new ConflictException("The doctor already has an appointment at that time.");
    }
}
