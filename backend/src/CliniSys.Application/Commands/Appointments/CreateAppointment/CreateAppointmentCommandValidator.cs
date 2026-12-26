using CliniSys.Application.Common.Interfaces;
using FluentValidation;

namespace CliniSys.Application.Commands.Appointments.CreateAppointment;

/// <summary>Validates <see cref="CreateAppointmentCommand"/>.</summary>
public class CreateAppointmentCommandValidator : AbstractValidator<CreateAppointmentCommand>
{
    /// <summary>Defines validation rules.</summary>
    /// <param name="clock">Clinic clock, for rejecting past start times.</param>
    public CreateAppointmentCommandValidator(IClinicClock clock)
    {
        RuleFor(x => x.PatientId).NotEmpty();
        RuleFor(x => x.DoctorId).NotEmpty();
        RuleFor(x => x.StartsAt)
            .MustAsync(async (startsAt, ct) => startsAt > await clock.GetLocalNowAsync(ct))
            .WithMessage("StartsAt must be in the future.");
        RuleFor(x => x.DurationMinutes).InclusiveBetween(5, 480);
    }
}
