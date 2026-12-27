using System.Globalization;
using CliniSys.Application.Common.Models;
using FluentValidation;

namespace CliniSys.Application.Commands.DoctorAvailability.ReplaceWorkingPeriods;

/// <summary>Validates <see cref="ReplaceWorkingPeriodsCommand"/>.</summary>
public class ReplaceWorkingPeriodsCommandValidator : AbstractValidator<ReplaceWorkingPeriodsCommand>
{
    /// <summary>Defines validation rules.</summary>
    public ReplaceWorkingPeriodsCommandValidator()
    {
        RuleFor(x => x.Periods).Cascade(CascadeMode.Stop)
            .NotNull()
            .Must(periods => periods.All(IsValid))
            .WithMessage("Each period needs a weekday from 0 to 6 and an HH:mm start time before its end time.")
            .Must(AreSeparate)
            .WithMessage("Periods on the same day must not overlap or touch.");
    }

    private static bool IsValid(WorkingPeriodModel? period) =>
        period is { DayOfWeek: >= 0 and <= 6 }
        && TryParse(period.StartTime, out var start)
        && TryParse(period.EndTime, out var end)
        && start < end;

    private static bool AreSeparate(IReadOnlyList<WorkingPeriodModel> periods) =>
        periods.GroupBy(p => p.DayOfWeek).All(day =>
        {
            // HH:mm strings sort chronologically.
            var ordered = day.OrderBy(p => p.StartTime, StringComparer.Ordinal).ToList();
            return ordered.Zip(ordered.Skip(1))
                .All(pair => string.CompareOrdinal(pair.First.EndTime, pair.Second.StartTime) < 0);
        });

    private static bool TryParse(string? value, out TimeOnly time) =>
        TimeOnly.TryParseExact(value, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out time);
}
