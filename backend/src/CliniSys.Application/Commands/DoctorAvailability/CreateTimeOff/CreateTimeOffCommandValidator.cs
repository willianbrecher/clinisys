using CliniSys.Application.Common.Scheduling;
using FluentValidation;

namespace CliniSys.Application.Commands.DoctorAvailability.CreateTimeOff;

/// <summary>Validates <see cref="CreateTimeOffCommand"/>.</summary>
public class CreateTimeOffCommandValidator : AbstractValidator<CreateTimeOffCommand>
{
    /// <summary>Defines validation rules.</summary>
    public CreateTimeOffCommandValidator()
    {
        RuleFor(x => x.EndsAt).Must((x, endsAt) => DateRangeRules.IsValid(x.StartsAt, endsAt))
            .WithMessage(DateRangeRules.Message);
        RuleFor(x => x.Reason).MaximumLength(200);
    }
}
