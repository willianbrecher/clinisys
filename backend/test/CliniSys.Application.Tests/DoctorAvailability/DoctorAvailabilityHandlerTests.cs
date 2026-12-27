using CliniSys.Application.Commands.DoctorAvailability.CreateTimeOff;
using CliniSys.Application.Commands.DoctorAvailability.DeleteTimeOff;
using CliniSys.Application.Commands.DoctorAvailability.ReplaceWorkingPeriods;
using CliniSys.Application.Common.Exceptions;
using CliniSys.Application.Common.Interfaces.Repositories;
using CliniSys.Application.Common.Models;
using CliniSys.Application.Queries.DoctorAvailability.GetAffectedAppointments;
using CliniSys.Application.Queries.DoctorAvailability.GetDoctorAvailability;
using CliniSys.Application.Tests.TestSupport;
using CliniSys.Domain.Entities;
using FluentAssertions;
using NSubstitute;

namespace CliniSys.Application.Tests.DoctorAvailability;

[TestFixture]
public class DoctorAvailabilityHandlerTests
{
    private static readonly DateTime From = Builders.FutureStart.Date;
    private static readonly DateTime To = From.AddDays(1);

    private Doctor _doctor = null!;
    private IDoctorRepository _doctors = null!;
    private IDoctorAvailabilityRepository _availability = null!;
    private IAppointmentRepository _appointments = null!;

    [SetUp]
    public void SetUp()
    {
        _doctor = Builders.Doctor();
        _doctors = Substitute.For<IDoctorRepository>();
        _doctors.GetByIdAsync(_doctor.Id, Arg.Any<CancellationToken>()).Returns(_doctor);
        _availability = Substitute.For<IDoctorAvailabilityRepository>();
        _appointments = Substitute.For<IAppointmentRepository>();
    }

    [Test]
    public async Task ReplaceWorkingPeriods_SavesTheParsedPeriods()
    {
        List<DoctorWorkingPeriod> saved = [];
        await _availability.ReplaceWorkingPeriodsAsync(
            _doctor.Id, Arg.Do<IEnumerable<DoctorWorkingPeriod>>(p => saved = p.ToList()), Arg.Any<CancellationToken>());

        await new ReplaceWorkingPeriodsCommandHandler(_doctors, _availability).Handle(
            new(_doctor.Id, [new WorkingPeriodModel(6, "08:00", "12:30")]), CancellationToken.None);

        var period = saved.Should().ContainSingle().Subject;
        period.DoctorId.Should().Be(_doctor.Id);
        period.DayOfWeek.Should().Be(DayOfWeek.Saturday);
        period.StartTime.Should().Be(new TimeOnly(8, 0));
        period.EndTime.Should().Be(new TimeOnly(12, 30));
        await _availability.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task ReplaceWorkingPeriods_WithEmptyList_ClearsTheSchedule()
    {
        await new ReplaceWorkingPeriodsCommandHandler(_doctors, _availability).Handle(
            new(_doctor.Id, []), CancellationToken.None);

        await _availability.Received(1).ReplaceWorkingPeriodsAsync(
            _doctor.Id, Arg.Is<IEnumerable<DoctorWorkingPeriod>>(p => !p.Any()), Arg.Any<CancellationToken>());
        await _availability.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task CreateTimeOff_SavesTheEntryAndReturnsItsId()
    {
        DoctorTimeOff? saved = null;
        await _availability.AddTimeOffAsync(Arg.Do<DoctorTimeOff>(t => saved = t), Arg.Any<CancellationToken>());

        var id = await new CreateTimeOffCommandHandler(_doctors, _availability).Handle(
            new(_doctor.Id, From, To, "Conference"), CancellationToken.None);

        saved.Should().BeEquivalentTo(new DoctorTimeOff
        {
            Id = id, DoctorId = _doctor.Id, StartsAt = From, EndsAt = To, Reason = "Conference",
        });
        await _availability.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task DeleteTimeOff_RemovesTheEntry()
    {
        var timeOff = Builders.TimeOff(doctorId: _doctor.Id);
        _availability.GetTimeOffByIdAsync(_doctor.Id, timeOff.Id, Arg.Any<CancellationToken>()).Returns(timeOff);

        await new DeleteTimeOffCommandHandler(_availability).Handle(
            new(_doctor.Id, timeOff.Id), CancellationToken.None);

        _availability.Received(1).RemoveTimeOff(timeOff);
        await _availability.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task DeleteTimeOff_OfAnotherDoctor_ThrowsNotFoundWithoutSaving()
    {
        var timeOff = Builders.TimeOff();
        _availability.GetTimeOffByIdAsync(timeOff.DoctorId, timeOff.Id, Arg.Any<CancellationToken>())
            .Returns(timeOff);

        var act = () => new DeleteTimeOffCommandHandler(_availability).Handle(
            new(_doctor.Id, timeOff.Id), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
        await _availability.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task GetDoctorAvailability_FormatsTimesWithoutAnOffset()
    {
        var timeOff = Builders.TimeOff(doctorId: _doctor.Id, reason: "Vacation");
        _availability.GetWorkingPeriodsAsync(_doctor.Id, Arg.Any<CancellationToken>())
            .Returns([Builders.WorkingPeriod(_doctor.Id)]);
        _availability.GetTimeOffAsync(_doctor.Id, From, To, Arg.Any<CancellationToken>()).Returns([timeOff]);

        var result = await new GetDoctorAvailabilityQueryHandler(_doctors, _availability).Handle(
            new(_doctor.Id, From, To), CancellationToken.None);

        result.WorkingPeriods.Should().Equal(new WorkingPeriodModel(1, "08:00", "18:00"));
        result.TimeOff.Should().Equal(
            new TimeOffModel(timeOff.Id, "2099-06-01T00:00:00", "2099-06-02T00:00:00", "Vacation"));
    }

    [Test]
    public async Task GetAffectedAppointments_MapsTheOverlappingAppointments()
    {
        var appointment = Builders.Appointment();
        appointment.Patient = Builders.Patient();
        _appointments.GetActiveByDoctorInRangeAsync(_doctor.Id, From, To, Arg.Any<CancellationToken>())
            .Returns([appointment]);

        var result = await new GetAffectedAppointmentsQueryHandler(_doctors, _appointments).Handle(
            new(_doctor.Id, From, To), CancellationToken.None);

        result.Should().Equal(
            new AffectedAppointmentModel(appointment.Id, "Ana Lima", "2099-06-01T10:00:00", 30));
    }

    [Test]
    public async Task UnknownDoctor_ThrowsNotFound()
    {
        var id = Guid.NewGuid();
        Func<Task>[] acts =
        [
            () => new ReplaceWorkingPeriodsCommandHandler(_doctors, _availability).Handle(new(id, []), default),
            () => new CreateTimeOffCommandHandler(_doctors, _availability).Handle(new(id, From, To, null), default),
            () => new GetDoctorAvailabilityQueryHandler(_doctors, _availability).Handle(new(id, From, To), default),
            () => new GetAffectedAppointmentsQueryHandler(_doctors, _appointments).Handle(new(id, From, To), default),
        ];

        foreach (var act in acts) await act.Should().ThrowAsync<NotFoundException>();
        await _availability.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
