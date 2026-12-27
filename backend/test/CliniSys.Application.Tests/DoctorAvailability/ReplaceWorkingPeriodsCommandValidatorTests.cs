using CliniSys.Application.Commands.DoctorAvailability.ReplaceWorkingPeriods;
using CliniSys.Application.Common.Models;
using FluentValidation.TestHelper;

namespace CliniSys.Application.Tests.DoctorAvailability;

[TestFixture]
public class ReplaceWorkingPeriodsCommandValidatorTests
{
    private readonly ReplaceWorkingPeriodsCommandValidator _validator = new();

    [Test]
    public void Empty_schedule_passes() => Validate().ShouldNotHaveAnyValidationErrors();

    [Test]
    public void Separate_periods_in_any_order_pass() =>
        Validate(new(1, "14:00", "18:00"), new(1, "08:00", "12:00"), new(2, "12:00", "14:00"))
            .ShouldNotHaveAnyValidationErrors();

    [TestCase(-1, "08:00", "12:00")]
    [TestCase(7, "08:00", "12:00")]
    [TestCase(1, "12:00", "08:00")]
    [TestCase(1, "08:00", "08:00")]
    [TestCase(1, "8:00", "12:00")]
    [TestCase(1, "08:00", "24:00")]
    [TestCase(1, "abc", "12:00")]
    [TestCase(1, null, "12:00")]
    public void Invalid_period_fails(int day, string? start, string? end) =>
        Validate(new WorkingPeriodModel(day, start!, end!)).ShouldHaveValidationErrorFor(x => x.Periods);

    [TestCase("11:59", "18:00")]
    [TestCase("12:00", "18:00")]
    [TestCase("09:00", "10:00")]
    public void Overlapping_or_touching_periods_fail(string start, string end) =>
        Validate(new(1, "08:00", "12:00"), new(1, start, end)).ShouldHaveValidationErrorFor(x => x.Periods);

    [Test]
    public void Missing_list_or_item_fails()
    {
        _validator.TestValidate(new ReplaceWorkingPeriodsCommand(Guid.NewGuid(), null!))
            .ShouldHaveValidationErrorFor(x => x.Periods);
        Validate([null!]).ShouldHaveValidationErrorFor(x => x.Periods);
    }

    private TestValidationResult<ReplaceWorkingPeriodsCommand> Validate(params WorkingPeriodModel[] periods) =>
        _validator.TestValidate(new ReplaceWorkingPeriodsCommand(Guid.NewGuid(), periods));
}
