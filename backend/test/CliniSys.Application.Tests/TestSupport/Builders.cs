using CliniSys.Application.Commands.Appointments.CreateAppointment;
using CliniSys.Application.Commands.Appointments.RescheduleAppointment;
using CliniSys.Application.Commands.Patients.CreatePatient;
using CliniSys.Application.Commands.Patients.UpdatePatient;
using CliniSys.Domain.Entities;
using CliniSys.Domain.Enums;

namespace CliniSys.Application.Tests.TestSupport;

/// <summary>
/// Factory helpers producing valid-by-default commands and entities. Each test overrides only
/// the field it exercises, keeping the arrange block about that field alone.
/// </summary>
public static class Builders
{
    public static readonly DateTime FutureStart =
        new(2099, 6, 1, 10, 0, 0, DateTimeKind.Utc);

    public static CreateAppointmentCommand CreateAppointmentCommand(
        Guid? patientId = null, Guid? doctorId = null, DateTime? startsAt = null,
        int durationMinutes = 30, string? notes = null, Guid? appointmentTypeId = null) =>
        new(patientId ?? Guid.NewGuid(), doctorId ?? Guid.NewGuid(),
            startsAt ?? FutureStart, durationMinutes, notes, appointmentTypeId);

    public static RescheduleAppointmentCommand RescheduleAppointmentCommand(
        Guid? id = null, DateTime? startsAt = null, int durationMinutes = 30, string? notes = null,
        Guid? appointmentTypeId = null) =>
        new(id ?? Guid.NewGuid(), startsAt ?? FutureStart, durationMinutes, notes, appointmentTypeId);

    public static CreatePatientCommand CreatePatientCommand(
        string fullName = "Ana Lima", DateOnly? dateOfBirth = null, string phone = "+55 11 90000-0000",
        string? email = "ana@example.com", string? notes = null,
        Guid? healthPlanId = null, string? healthPlanNumber = null, bool? receivesReminders = null) =>
        new(fullName, dateOfBirth ?? new DateOnly(1990, 1, 1), phone, email, notes,
            healthPlanId, healthPlanNumber, receivesReminders);

    public static UpdatePatientCommand UpdatePatientCommand(
        Guid? id = null, string fullName = "Ana Lima", DateOnly? dateOfBirth = null,
        string phone = "+55 11 90000-0000", string? email = "ana@example.com", string? notes = null,
        Guid? healthPlanId = null, string? healthPlanNumber = null, bool? receivesReminders = null) =>
        new(id ?? Guid.NewGuid(), fullName, dateOfBirth ?? new DateOnly(1990, 1, 1), phone, email,
            notes, healthPlanId, healthPlanNumber, receivesReminders);

    // Fully qualified: the CliniSys.Application.Tests.ClinicSettings test namespace shadows the
    // entity type here, the same clash the production handlers work around.
    public static Domain.Entities.ClinicSettings ClinicSettings(
        string openDays = "1,2,3,4,5", TimeOnly? openTime = null, TimeOnly? closeTime = null) =>
        new()
        {
            Id = Guid.NewGuid(),
            OpenDays = openDays,
            OpenTime = openTime ?? new TimeOnly(8, 0),
            CloseTime = closeTime ?? new TimeOnly(18, 0),
        };

    public static Appointment Appointment(
        Guid? id = null, Guid? doctorId = null, Guid? patientId = null, DateTime? startsAt = null,
        int durationMinutes = 30, AppointmentStatus status = AppointmentStatus.Scheduled) =>
        new()
        {
            Id = id ?? Guid.NewGuid(),
            DoctorId = doctorId ?? Guid.NewGuid(),
            PatientId = patientId ?? Guid.NewGuid(),
            StartsAt = startsAt ?? FutureStart,
            ScheduledAt = new DateTime(2099, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            DurationMinutes = durationMinutes,
            Status = status,
        };

    public static HealthPlan HealthPlan(
        Guid? id = null, string name = "Plano Saúde", string? notes = null, bool isActive = true) =>
        new() { Id = id ?? Guid.NewGuid(), Name = name, Notes = notes, IsActive = isActive };

    public static Patient Patient(
        Guid? id = null, string fullName = "Ana Lima", HealthPlan? healthPlan = null,
        string? healthPlanNumber = null) =>
        new()
        {
            Id = id ?? Guid.NewGuid(),
            FullName = fullName,
            DateOfBirth = new DateOnly(1990, 1, 1),
            Phone = "+55 11 90000-0000",
            Email = "ana@example.com",
            Notes = "Allergic to penicillin",
            HealthPlanId = healthPlan?.Id,
            HealthPlan = healthPlan,
            HealthPlanNumber = healthPlanNumber,
        };

    public static ApplicationUser User(
        Guid? id = null, string fullName = "Dr. Bruno Reis", string email = "bruno@example.com",
        ThemePreference theme = ThemePreference.System, string language = "en-US") =>
        new()
        {
            Id = id ?? Guid.NewGuid(),
            FullName = fullName,
            Email = email,
            ThemePreference = theme,
            LanguagePreference = language,
        };

    public static Doctor Doctor(
        Guid? id = null, ApplicationUser? user = null, string specialty = "Cardiology")
    {
        user ??= User();
        return new() { Id = id ?? Guid.NewGuid(), UserId = user.Id, User = user, Specialty = specialty };
    }

    public static DoctorWorkingPeriod WorkingPeriod(
        Guid? doctorId = null, DayOfWeek dayOfWeek = DayOfWeek.Monday,
        TimeOnly? startTime = null, TimeOnly? endTime = null) =>
        new()
        {
            Id = Guid.NewGuid(),
            DoctorId = doctorId ?? Guid.NewGuid(),
            DayOfWeek = dayOfWeek,
            StartTime = startTime ?? new TimeOnly(8, 0),
            EndTime = endTime ?? new TimeOnly(18, 0),
        };

    public static DoctorTimeOff TimeOff(
        Guid? id = null, Guid? doctorId = null, DateTime? startsAt = null, DateTime? endsAt = null,
        string? reason = null) =>
        new()
        {
            Id = id ?? Guid.NewGuid(),
            DoctorId = doctorId ?? Guid.NewGuid(),
            StartsAt = startsAt ?? FutureStart.Date,
            EndsAt = endsAt ?? FutureStart.Date.AddDays(1),
            Reason = reason,
        };

    public static AppointmentType AppointmentType(
        Guid? id = null, string name = "First visit", int defaultDurationMinutes = 45,
        string color = "#8b5cf6", bool isActive = true) =>
        new()
        {
            Id = id ?? Guid.NewGuid(),
            Name = name,
            DefaultDurationMinutes = defaultDurationMinutes,
            Color = color,
            IsActive = isActive,
        };
}
