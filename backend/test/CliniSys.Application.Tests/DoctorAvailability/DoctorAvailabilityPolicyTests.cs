using CliniSys.Application.Common.Exceptions;
using CliniSys.Application.Common.Scheduling;
using CliniSys.Application.Tests.TestSupport;
using CliniSys.Domain.Entities;
using FluentAssertions;

namespace CliniSys.Application.Tests.DoctorAvailability;

[TestFixture]
public class DoctorAvailabilityPolicyTests
{
    private static readonly DateTime Monday = Builders.FutureStart.Date;

    private static readonly DoctorWorkingPeriod[] SplitShift =
    [
        Builders.WorkingPeriod(startTime: new TimeOnly(8, 0), endTime: new TimeOnly(12, 0)),
        Builders.WorkingPeriod(startTime: new TimeOnly(14, 0), endTime: new TimeOnly(18, 0)),
    ];

    [Test]
    public void NoSchedule_IsAvailable() =>
        Check(Monday.AddHours(3), 30, [], []).Should().NotThrow();

    [TestCase("08:00", 30)]
    [TestCase("11:30", 30)]
    [TestCase("08:00", 240)]
    [TestCase("14:00", 240)]
    public void InsideAPeriod_IsAvailable(string start, int duration) =>
        Check(At(start), duration, SplitShift, []).Should().NotThrow();

    [TestCase("07:59", 30)]
    [TestCase("11:31", 30)]
    [TestCase("11:00", 240)]
    [TestCase("12:30", 30)]
    [TestCase("17:45", 480)]
    public void OutsideThePeriods_Throws(string start, int duration) =>
        Check(At(start), duration, SplitShift, [])
            .Should().Throw<ConflictException>().WithMessage("*does not work at that time*");

    [Test]
    public void WeekdayWithoutPeriods_Throws() =>
        Check(Monday.AddDays(1).AddHours(9), 30, SplitShift, [])
            .Should().Throw<ConflictException>().WithMessage("*does not work at that time*");

    [TestCase("09:00", "10:00")]
    [TestCase("10:30", "11:00")]
    public void TimeOffTouchingTheAppointment_IsAvailable(string from, string to) =>
        Check(At("10:00"), 30, [], [Builders.TimeOff(startsAt: At(from), endsAt: At(to))])
            .Should().NotThrow();

    [TestCase("09:00", "10:01")]
    [TestCase("10:29", "11:00")]
    [TestCase("10:10", "10:20")]
    [TestCase("00:00", "23:59")]
    public void TimeOffOverlappingTheAppointment_Throws(string from, string to) =>
        Check(At("10:00"), 30, [], [Builders.TimeOff(startsAt: At(from), endsAt: At(to))])
            .Should().Throw<ConflictException>().WithMessage("*on time off*");

    private static DateTime At(string time) => Monday.Add(TimeOnly.Parse(time).ToTimeSpan());

    private static Action Check(
        DateTime startsAt, int duration, DoctorWorkingPeriod[] periods, DoctorTimeOff[] timeOff) =>
        () => DoctorAvailabilityPolicy.EnsureAvailable(startsAt, duration, periods, timeOff);
}
