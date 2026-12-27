using CliniSys.Application.Queries.Reports.GetAppointmentReport;
using FluentAssertions;

namespace CliniSys.Application.Tests.Reports;

[TestFixture]
public class GetAppointmentReportQueryValidatorTests
{
    private static readonly DateOnly From = new(2099, 6, 1);

    [TestCase(0, true)]
    [TestCase(365, true)]
    [TestCase(366, false)]
    [TestCase(-1, false)]
    public void Validate_ChecksTheOrderAndLengthOfThePeriod(int days, bool valid) =>
        IsValid(From, From.AddDays(days)).Should().Be(valid);

    [Test]
    public void Validate_RequiresBothDates()
    {
        IsValid(null, From).Should().BeFalse();
        IsValid(From, null).Should().BeFalse();
        IsValid(null, null).Should().BeFalse();
    }

    [Test]
    public void Validate_AcceptsTheLimitsOfTheCalendarWithoutFailing()
    {
        IsValid(DateOnly.MinValue, DateOnly.MaxValue).Should().BeFalse();
        IsValid(DateOnly.MaxValue, DateOnly.MaxValue).Should().BeTrue();
    }

    private static bool IsValid(DateOnly? from, DateOnly? to) =>
        new GetAppointmentReportQueryValidator().Validate(new GetAppointmentReportQuery(from, to, null)).IsValid;
}
