using CliniSys.Application.Commands.Appointments.CreateAppointment;
using CliniSys.Application.Common.Exceptions;
using CliniSys.Application.Common.Interfaces.Repositories;
using CliniSys.Application.Tests.TestSupport;
using CliniSys.Domain.Entities;
using CliniSys.Domain.Enums;
using FluentAssertions;
using NSubstitute;

namespace CliniSys.Application.Tests.Appointments;

[TestFixture]
public class CreateAppointmentCommandHandlerTests
{
    private static readonly DateTime Monday = Builders.FutureStart.Date;

    private static readonly DateTimeOffset Now = new(2099, 5, 20, 12, 0, 0, TimeSpan.Zero);

    private IAppointmentRepository _appointments = null!;
    private IClinicSettingsRepository _settings = null!;
    private IDoctorAvailabilityRepository _availability = null!;
    private IAppointmentTypeRepository _types = null!;
    private CreateAppointmentCommandHandler _sut = null!;

    [SetUp]
    public void SetUp()
    {
        _appointments = Substitute.For<IAppointmentRepository>();
        _settings = Substitute.For<IClinicSettingsRepository>();
        _settings.GetSingletonAsync(Arg.Any<CancellationToken>()).Returns(Builders.ClinicSettings());
        GivenExisting();
        _availability = Substitute.For<IDoctorAvailabilityRepository>();
        GivenAvailability();
        _types = Substitute.For<IAppointmentTypeRepository>();
        _sut = new CreateAppointmentCommandHandler(_appointments, _settings, _availability, _types, new FixedTimeProvider(Now));
    }

    [Test]
    public async Task Handle_WithFreeSlot_SavesAppointmentAndReturnsItsId()
    {
        var command = Builders.CreateAppointmentCommand(notes: "First visit");
        Appointment? added = null;
        await _appointments.AddAsync(Arg.Do<Appointment>(a => added = a), Arg.Any<CancellationToken>());

        var id = await _sut.Handle(command, CancellationToken.None);

        id.Should().NotBeEmpty();
        added.Should().NotBeNull();
        added!.Id.Should().Be(id);
        added.ScheduledAt.Should().Be(Now.UtcDateTime);
        added.PatientId.Should().Be(command.PatientId);
        added.DoctorId.Should().Be(command.DoctorId);
        added.StartsAt.Should().Be(command.StartsAt);
        added.DurationMinutes.Should().Be(command.DurationMinutes);
        added.Notes.Should().Be("First visit");
        added.Status.Should().Be(AppointmentStatus.Scheduled);
        await _appointments.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task Handle_ChecksOverlapForTheRequestedDoctorAndDate()
    {
        var command = Builders.CreateAppointmentCommand();

        await _sut.Handle(command, CancellationToken.None);

        await _appointments.Received(1).GetByDoctorAndDateAsync(
            command.DoctorId, DateOnly.FromDateTime(command.StartsAt), Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task Handle_OnClosedDay_ThrowsConflictWithoutSaving()
    {
        var sunday = Builders.FutureStart.AddDays(-1);

        await ShouldConflict(Builders.CreateAppointmentCommand(startsAt: sunday), "*not open on that day*");
    }

    [TestCase(7, 59, 30)]
    [TestCase(17, 31, 30)]
    [TestCase(18, 0, 30)]
    [TestCase(17, 0, 480)]
    public async Task Handle_OutsideOpenHours_ThrowsConflictWithoutSaving(int hour, int minute, int duration)
    {
        var startsAt = Monday.AddHours(hour).AddMinutes(minute);

        await ShouldConflict(
            Builders.CreateAppointmentCommand(startsAt: startsAt, durationMinutes: duration),
            "*outside clinic open hours*");
    }

    [TestCase(8, 0)]
    [TestCase(17, 30)]
    public async Task Handle_TouchingOpenHoursBoundary_Saves(int hour, int minute)
    {
        var startsAt = Monday.AddHours(hour).AddMinutes(minute);

        await _sut.Handle(Builders.CreateAppointmentCommand(startsAt: startsAt), CancellationToken.None);

        await _appointments.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [TestCase(-15, 30)]
    [TestCase(0, 30)]
    [TestCase(15, 30)]
    [TestCase(10, 5)]
    [TestCase(-10, 60)]
    public async Task Handle_WhenDoctorIsBusy_ThrowsConflictWithoutSaving(int offsetMinutes, int duration)
    {
        GivenExisting(Builders.Appointment());

        await ShouldConflict(
            Builders.CreateAppointmentCommand(
                startsAt: Builders.FutureStart.AddMinutes(offsetMinutes), durationMinutes: duration),
            "*already has an appointment*");
    }

    [TestCase(-30)]
    [TestCase(30)]
    public async Task Handle_BackToBackWithAnotherAppointment_Saves(int offsetMinutes)
    {
        GivenExisting(Builders.Appointment());
        var startsAt = Builders.FutureStart.AddMinutes(offsetMinutes);

        await _sut.Handle(Builders.CreateAppointmentCommand(startsAt: startsAt), CancellationToken.None);

        await _appointments.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task Handle_WhenOverlapIsCancelled_Saves()
    {
        GivenExisting(Builders.Appointment(status: AppointmentStatus.Cancelled));

        await _sut.Handle(Builders.CreateAppointmentCommand(), CancellationToken.None);

        await _appointments.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    private void GivenExisting(params Appointment[] existing) =>
        _appointments.GetByDoctorAndDateAsync(
                Arg.Any<Guid>(), Arg.Any<DateOnly>(), Arg.Any<CancellationToken>())
            .Returns(existing.ToList());

    [Test]
    public async Task Handle_WhenDoctorDoesNotWorkThen_ThrowsConflictWithoutSaving()
    {
        GivenAvailability(periods: [Builders.WorkingPeriod(startTime: new TimeOnly(14, 0))]);

        await ShouldConflict(Builders.CreateAppointmentCommand(), "*does not work at that time*");
    }

    [Test]
    public async Task Handle_WhenDoctorIsOnTimeOff_ThrowsConflictWithoutSaving()
    {
        GivenAvailability(timeOff: [Builders.TimeOff()]);

        await ShouldConflict(Builders.CreateAppointmentCommand(), "*on time off*");
    }

    [Test]
    public async Task Handle_ChecksAvailabilityOfTheRequestedDoctorAndTime()
    {
        var command = Builders.CreateAppointmentCommand(durationMinutes: 45);

        await _sut.Handle(command, CancellationToken.None);

        await _availability.Received(1).GetWorkingPeriodsAsync(command.DoctorId, Arg.Any<CancellationToken>());
        await _availability.Received(1).GetTimeOffAsync(
            command.DoctorId, command.StartsAt, command.StartsAt.AddMinutes(45), Arg.Any<CancellationToken>());
    }

    private void GivenAvailability(DoctorWorkingPeriod[]? periods = null, DoctorTimeOff[]? timeOff = null)
    {
        _availability.GetWorkingPeriodsAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns((periods ?? []).ToList());
        _availability.GetTimeOffAsync(
                Arg.Any<Guid>(), Arg.Any<DateTime>(), Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
            .Returns((timeOff ?? []).ToList());
    }

    [Test]
    public async Task Handle_WithActiveType_SavesIt()
    {
        var type = GivenType();
        Appointment? added = null;
        await _appointments.AddAsync(Arg.Do<Appointment>(a => added = a), Arg.Any<CancellationToken>());

        await _sut.Handle(Builders.CreateAppointmentCommand(appointmentTypeId: type.Id), CancellationToken.None);

        added!.AppointmentTypeId.Should().Be(type.Id);
    }

    [Test]
    public async Task Handle_WithInactiveType_ThrowsConflictWithoutSaving() =>
        await ShouldConflict(
            Builders.CreateAppointmentCommand(appointmentTypeId: GivenType(isActive: false).Id), "*type is inactive*");

    [Test]
    public async Task Handle_WithUnknownType_ThrowsNotFoundWithoutSaving()
    {
        var act = () => _sut.Handle(
            Builders.CreateAppointmentCommand(appointmentTypeId: Guid.NewGuid()), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
        await _appointments.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    private AppointmentType GivenType(bool isActive = true)
    {
        var type = Builders.AppointmentType(isActive: isActive);
        _types.GetByIdAsync(type.Id, Arg.Any<CancellationToken>()).Returns(type);
        return type;
    }

    private async Task ShouldConflict(CreateAppointmentCommand command, string message)
    {
        var act = () => _sut.Handle(command, CancellationToken.None);

        await act.Should().ThrowAsync<ConflictException>().WithMessage(message);
        await _appointments.DidNotReceive().AddAsync(Arg.Any<Appointment>(), Arg.Any<CancellationToken>());
        await _appointments.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
