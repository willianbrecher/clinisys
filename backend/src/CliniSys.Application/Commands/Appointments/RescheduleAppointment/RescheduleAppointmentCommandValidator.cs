using CliniSys.Application.Common.Interfaces;
using FluentValidation;

namespace CliniSys.Application.Commands.Appointments.RescheduleAppointment;

/// <summary>Validates <see cref="RescheduleAppointmentCommand"/>.</summary>
public class RescheduleAppointmentCommandValidator : AbstractValidator<RescheduleAppointmentCommand>
{
    /// <summary>Defines validation rules.</summary>
    /// <param name="clock">Clinic clock, for rejecting past start times.</param>
    public RescheduleAppointmentCommandValidator(IClinicClock clock)
    {
        RuleFor(x => x.StartsAt)
            .MustAsync(async (startsAt, ct) => startsAt > await clock.GetLocalNowAsync(ct))
            .WithMessage("StartsAt must be in the future.");
        RuleFor(x => x.DurationMinutes).InclusiveBetween(5, 480);
    }
}
