using CliniSys.Application.Commands.DoctorAvailability.CreateTimeOff;
using CliniSys.Application.Queries.DoctorAvailability.GetAffectedAppointments;
using CliniSys.Application.Queries.DoctorAvailability.GetDoctorAvailability;
using CliniSys.Application.Tests.TestSupport;
using FluentAssertions;

namespace CliniSys.Application.Tests.DoctorAvailability;

[TestFixture]
public class DateRangeValidatorTests
{
    private static readonly DateTime Start = Builders.FutureStart.Date;

    private static IEnumerable<TestCaseData> Ranges()
    {
        yield return new TestCaseData(Start, Start.AddMinutes(1), true);
        yield return new TestCaseData(Start, Start.AddDays(366), true);
        yield return new TestCaseData(Start, Start.AddDays(366).AddMinutes(1), false);
        yield return new TestCaseData(Start, Start, false);
        yield return new TestCaseData(Start, Start.AddDays(-1), false);
        yield return new TestCaseData(default(DateTime), default(DateTime).AddDays(1), false);
    }

    [TestCaseSource(nameof(Ranges))]
    public void Every_range_is_checked(DateTime from, DateTime to, bool valid)
    {
        var doctorId = Guid.NewGuid();

        new CreateTimeOffCommandValidator()
            .Validate(new CreateTimeOffCommand(doctorId, from, to, null)).IsValid.Should().Be(valid);
        new GetDoctorAvailabilityQueryValidator()
            .Validate(new GetDoctorAvailabilityQuery(doctorId, from, to)).IsValid.Should().Be(valid);
        new GetAffectedAppointmentsQueryValidator()
            .Validate(new GetAffectedAppointmentsQuery(doctorId, from, to)).IsValid.Should().Be(valid);
    }

    [TestCase(200, true)]
    [TestCase(201, false)]
    public void Reason_is_limited_to_200_characters(int length, bool valid) =>
        new CreateTimeOffCommandValidator()
            .Validate(new CreateTimeOffCommand(Guid.NewGuid(), Start, Start.AddDays(1), new string('a', length)))
            .IsValid.Should().Be(valid);
}
