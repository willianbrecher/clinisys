using CliniSys.Application.Common.Scheduling;
using FluentValidation;

namespace CliniSys.Application.Queries.DoctorAvailability.GetDoctorAvailability;

/// <summary>Validates <see cref="GetDoctorAvailabilityQuery"/>.</summary>
public class GetDoctorAvailabilityQueryValidator : AbstractValidator<GetDoctorAvailabilityQuery>
{
    /// <summary>Defines validation rules.</summary>
    public GetDoctorAvailabilityQueryValidator() =>
        RuleFor(x => x.To).Must((x, to) => DateRangeRules.IsValid(x.From, to))
            .WithMessage(DateRangeRules.Message);
}
