using CliniSys.Application.Common.Scheduling;
using CliniSys.Application.Tests.TestSupport;
using CliniSys.Domain.Entities;
using FluentAssertions;

namespace CliniSys.Application.Tests.Reports;

[TestFixture]
public class OccupancyCalculatorTests
{
    private static readonly DateOnly Monday = new(2099, 6, 1);
    private static readonly DateOnly Sunday = Monday.AddDays(6);

    private static readonly OpeningHours Opening = new(
        new HashSet<DayOfWeek>
            { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday },
        new TimeOnly(8, 0), new TimeOnly(18, 0));

    [Test]
    public void GetAvailable_WithoutWorkingPeriods_UsesTheOpeningHoursOfOpenDays() =>
        Minutes(Monday, Sunday, []).Should().Be(5 * 600);

    [Test]
    public void GetAvailable_WithSeveralPeriods_AddsThemOnTheirWeekdaysOnly() =>
        Minutes(Monday, Sunday, [Period(DayOfWeek.Monday, 8, 12), Period(DayOfWeek.Monday, 14, 17), Period(DayOfWeek.Friday, 9, 10)])
            .Should().Be((4 + 3 + 1) * 60);

    [Test]
    public void GetAvailable_LeavesOutTimeWhenTheClinicIsClosed() =>
        Minutes(Monday, Sunday, [Period(DayOfWeek.Monday, 6, 9), Period(DayOfWeek.Tuesday, 17, 20),
                Period(DayOfWeek.Wednesday, 19, 21), Period(DayOfWeek.Saturday, 8, 12)])
            .Should().Be(2 * 60);

    [Test]
    public void GetAvailable_IncludesBothEndsOfTheRange()
    {
        Minutes(Monday, Monday, []).Should().Be(600);
        Minutes(Monday, Monday.AddDays(1), []).Should().Be(1200);
        Minutes(Monday, Monday.AddDays(7), []).Should().Be(6 * 600);
    }

    [TestCase(10, 12, 480, TestName = "GetAvailable_TimeOffInTheMiddle")]
    [TestCase(0, 9, 540, TestName = "GetAvailable_TimeOffAtTheStart")]
    [TestCase(17, 23, 540, TestName = "GetAvailable_TimeOffAtTheEnd")]
    [TestCase(0, 24, 0, TestName = "GetAvailable_TimeOffAllDay")]
    [TestCase(18, 24, 600, TestName = "GetAvailable_TimeOffOutsideWorkingHours")]
    public void GetAvailable_SubtractsTimeOff(int fromHour, int toHour, int expected) =>
        Minutes(Monday, Monday, [], Off(fromHour, toHour)).Should().Be(expected);

    [Test]
    public void GetAvailable_CountsOverlappingTimeOffOnce() =>
        Minutes(Monday, Monday, [], Off(9, 12), Off(11, 13), Off(10, 11)).Should().Be(600 - 240);

    [Test]
    public void GetAvailable_SubtractsTimeOffAcrossDays() =>
        Minutes(Monday, Monday.AddDays(2), [], Off(17, 24 + 9)).Should().Be(3 * 600 - 120);

    [Test]
    public void CountMinutes_CountsOverlappingTimeOnceInAnyOrder() =>
        OccupancyCalculator.CountMinutes([Slot(10, 11), Slot(8, 12), Slot(11, 13), Slot(15, 16)]).Should().Be(360);

    [Test]
    public void CountMinutes_WithoutSlots_IsZero() => OccupancyCalculator.CountMinutes([]).Should().Be(0);

    private static int Minutes(
        DateOnly from, DateOnly to, DoctorWorkingPeriod[] periods, params DoctorTimeOff[] timeOff) =>
        OccupancyCalculator.CountMinutes(OccupancyCalculator.GetAvailable(from, to, Opening, periods, timeOff));

    private static DoctorWorkingPeriod Period(DayOfWeek day, int startHour, int endHour) =>
        Builders.WorkingPeriod(dayOfWeek: day, startTime: new TimeOnly(startHour, 0), endTime: new TimeOnly(endHour, 0));

    private static DoctorTimeOff Off(int fromHour, int toHour) =>
        Builders.TimeOff(startsAt: At(fromHour), endsAt: At(toHour));

    private static TimeSlot Slot(int fromHour, int toHour) => new(At(fromHour), At(toHour));

    private static DateTime At(int hour) => Monday.ToDateTime(TimeOnly.MinValue).AddHours(hour);
}
