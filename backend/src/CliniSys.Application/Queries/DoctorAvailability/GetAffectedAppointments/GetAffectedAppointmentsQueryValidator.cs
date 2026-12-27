using CliniSys.Application.Common.Scheduling;
using FluentValidation;

namespace CliniSys.Application.Queries.DoctorAvailability.GetAffectedAppointments;

/// <summary>Validates <see cref="GetAffectedAppointmentsQuery"/>.</summary>
public class GetAffectedAppointmentsQueryValidator : AbstractValidator<GetAffectedAppointmentsQuery>
{
    /// <summary>Defines validation rules.</summary>
    public GetAffectedAppointmentsQueryValidator() =>
        RuleFor(x => x.EndsAt).Must((x, endsAt) => DateRangeRules.IsValid(x.StartsAt, endsAt))
            .WithMessage(DateRangeRules.Message);
}
