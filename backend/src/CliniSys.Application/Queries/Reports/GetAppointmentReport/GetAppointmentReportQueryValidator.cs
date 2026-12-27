using FluentValidation;

namespace CliniSys.Application.Queries.Reports.GetAppointmentReport;

/// <summary>Validates <see cref="GetAppointmentReportQuery"/>.</summary>
public class GetAppointmentReportQueryValidator : AbstractValidator<GetAppointmentReportQuery>
{
    private const int MaxDays = 366;

    /// <summary>Defines validation rules.</summary>
    public GetAppointmentReportQueryValidator()
    {
        RuleFor(x => x.From).NotNull().WithMessage("From is required.");
        RuleFor(x => x.To).NotNull().WithMessage("To is required.");
        RuleFor(x => x.To)
            .Must((x, to) => x.From <= to && to.Value.DayNumber - x.From.Value.DayNumber < MaxDays)
            .WithMessage($"The period can't end before it starts and covers at most {MaxDays} days.")
            .When(x => x.From is not null && x.To is not null);
    }
}
