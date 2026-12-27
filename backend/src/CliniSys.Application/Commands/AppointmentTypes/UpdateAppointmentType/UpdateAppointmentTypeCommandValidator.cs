using FluentValidation;

namespace CliniSys.Application.Commands.AppointmentTypes.UpdateAppointmentType;

/// <summary>Validates <see cref="UpdateAppointmentTypeCommand"/>.</summary>
public class UpdateAppointmentTypeCommandValidator : AbstractValidator<UpdateAppointmentTypeCommand>
{
    /// <summary>Defines validation rules.</summary>
    public UpdateAppointmentTypeCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.DefaultDurationMinutes).InclusiveBetween(5, 480);
        RuleFor(x => x.Color).NotNull().Matches(@"\A#[0-9a-fA-F]{6}\z")
            .WithMessage("Color must be in #RRGGBB format.");
    }
}
