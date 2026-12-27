using CliniSys.Application.Commands.Appointments.RescheduleAppointment;
using CliniSys.Application.Common.Exceptions;
using CliniSys.Application.Common.Interfaces.Repositories;
using CliniSys.Application.Tests.TestSupport;
using CliniSys.Domain.Entities;
using CliniSys.Domain.Enums;
using FluentAssertions;
using NSubstitute;

namespace CliniSys.Application.Tests.Appointments;

[TestFixture]
public class RescheduleAppointmentCommandHandlerTests
{
    private static readonly DateTime Monday = Builders.FutureStart.Date;

    private static readonly DateTimeOffset Now = new(2099, 5, 20, 12, 0, 0, TimeSpan.Zero);

    private IAppointmentRepository _appointments = null!;
    private IDoctorAvailabilityRepository _availability = null!;
    private IAppointmentTypeRepository _types = null!;
    private Appointment _appointment = null!;
    private RescheduleAppointmentCommandHandler _sut = null!;

    [SetUp]
    public void SetUp()
    {
        _appointments = Substitute.For<IAppointmentRepository>();
        _appointment = Builders.Appointment();
        _appointments.GetByIdAsync(_appointment.Id, Arg.Any<CancellationToken>()).Returns(_appointment);
        GivenExisting(_appointment);
        var settings = Substitute.For<IClinicSettingsRepository>();
        settings.GetSingletonAsync(Arg.Any<CancellationToken>()).Returns(Builders.ClinicSettings());
        _availability = Substitute.For<IDoctorAvailabilityRepository>();
        GivenAvailability();
        _types = Substitute.For<IAppointmentTypeRepository>();
        _sut = new RescheduleAppointmentCommandHandler(_appointments, settings, _availability, _types, new FixedTimeProvider(Now));
    }

    [Test]
    public async Task Handle_WithFreeSlot_MovesAppointmentAndSaves()
    {
        var newStart = Builders.FutureStart.AddDays(1);

        await _sut.Handle(Command(newStart, 45), CancellationToken.None);

        _appointment.StartsAt.Should().Be(newStart);
        _appointment.DurationMinutes.Should().Be(45);
        await _appointments.Received(1).GetByDoctorAndDateAsync(
            _appointment.DoctorId, DateOnly.FromDateTime(newStart), Arg.Any<CancellationToken>());
        _appointments.Received(1).Update(_appointment);
        await _appointments.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [TestCase(1, true)]
    [TestCase(0, false)]
    public async Task Handle_UpdatesScheduledAtOnlyWhenTheTimeChanges(int daysLater, bool changes)
    {
        var before = _appointment.ScheduledAt;

        await _sut.Handle(
            Builders.RescheduleAppointmentCommand(
                _appointment.Id, Builders.FutureStart.AddDays(daysLater), 45, "New notes"),
            CancellationToken.None);

        _appointment.ScheduledAt.Should().Be(changes ? Now.UtcDateTime : before);
    }

    [TestCase("Bring exams", "Bring exams")]
    [TestCase("", "")]
    [TestCase(null, "Original")]
    public async Task Handle_UpdatesNotesOnlyWhenProvided(string? notes, string expected)
    {
        _appointment.Notes = "Original";

        await _sut.Handle(
            Builders.RescheduleAppointmentCommand(_appointment.Id, notes: notes), CancellationToken.None);

        _appointment.Notes.Should().Be(expected);
        await _appointments.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [TestCase(AppointmentStatus.Arrived)]
    [TestCase(AppointmentStatus.InProgress)]
    public async Task Handle_OnceThePatientArrived_KeepsTheTimeButAcceptsOtherChanges(AppointmentStatus status)
    {
        _appointment.Status = status;

        await ShouldConflict(Command(Builders.FutureStart.AddMinutes(30)), "*already arrived*");
        await _sut.Handle(Command(Builders.FutureStart, 45), CancellationToken.None);

        _appointment.StartsAt.Should().Be(Builders.FutureStart);
        _appointment.DurationMinutes.Should().Be(45);
    }

    [Test]
    public async Task Handle_WhenOnlyOverlapIsItself_Saves()
    {
        await _sut.Handle(Command(Builders.FutureStart.AddMinutes(10)), CancellationToken.None);

        await _appointments.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task Handle_WhenOverlapIsCancelled_Saves()
    {
        GivenExisting(_appointment, Builders.Appointment(status: AppointmentStatus.Cancelled));

        await _sut.Handle(Command(Builders.FutureStart), CancellationToken.None);

        await _appointments.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task Handle_WhenDoctorIsBusy_ThrowsConflictWithoutSaving()
    {
        var newStart = Builders.FutureStart.AddHours(2);
        GivenExisting(_appointment, Builders.Appointment(startsAt: newStart));

        await ShouldConflict(Command(newStart.AddMinutes(15)), "*already has an appointment*");
    }

    [Test]
    public async Task Handle_OnClosedDay_ThrowsConflictWithoutSaving() =>
        await ShouldConflict(Command(Builders.FutureStart.AddDays(-1)), "*not open on that day*");

    [TestCase(7, 59, 30)]
    [TestCase(17, 31, 30)]
    [TestCase(17, 0, 480)]
    public async Task Handle_OutsideOpenHours_ThrowsConflictWithoutSaving(int hour, int minute, int duration) =>
        await ShouldConflict(
            Command(Monday.AddHours(hour).AddMinutes(minute), duration), "*outside clinic open hours*");

    [TestCase(AppointmentStatus.Completed)]
    [TestCase(AppointmentStatus.Cancelled)]
    public async Task Handle_WhenAppointmentIsClosed_ThrowsConflictWithoutSaving(AppointmentStatus status)
    {
        _appointment.Status = status;

        await ShouldConflict(
            Command(Builders.FutureStart.AddHours(1)), "*completed or cancelled*");
    }

    [Test]
    public async Task Handle_WhenAppointmentIsMissing_ThrowsNotFound()
    {
        var act = () => _sut.Handle(Builders.RescheduleAppointmentCommand(), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
        await _appointments.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task Handle_WhenDoctorDoesNotWorkThen_ThrowsConflictWithoutSaving()
    {
        GivenAvailability(periods: [Builders.WorkingPeriod(startTime: new TimeOnly(14, 0))]);

        await ShouldConflict(Command(Builders.FutureStart.AddHours(1)), "*does not work at that time*");
    }

    [Test]
    public async Task Handle_WhenDoctorIsOnTimeOff_ThrowsConflictWithoutSaving()
    {
        GivenAvailability(timeOff: [Builders.TimeOff()]);

        await ShouldConflict(Command(Builders.FutureStart.AddHours(1)), "*on time off*");
    }

    [Test]
    public async Task Handle_ChecksAvailabilityOfTheAppointmentsDoctorAtTheNewTime()
    {
        var newStart = Builders.FutureStart.AddHours(1);

        await _sut.Handle(Command(newStart, 45), CancellationToken.None);

        await _availability.Received(1).GetWorkingPeriodsAsync(
            _appointment.DoctorId, Arg.Any<CancellationToken>());
        await _availability.Received(1).GetTimeOffAsync(
            _appointment.DoctorId, newStart, newStart.AddMinutes(45), Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task Handle_WithAnotherActiveType_ChangesIt()
    {
        _appointment.AppointmentTypeId = GivenType().Id;
        var type = GivenType();

        await _sut.Handle(CommandWithType(type.Id), CancellationToken.None);

        _appointment.AppointmentTypeId.Should().Be(type.Id);
        await _appointments.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task Handle_WithTheSameTypeNowInactive_KeepsIt()
    {
        var type = GivenType(isActive: false);
        _appointment.AppointmentTypeId = type.Id;

        await _sut.Handle(CommandWithType(type.Id), CancellationToken.None);

        _appointment.AppointmentTypeId.Should().Be(type.Id);
        await _appointments.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task Handle_WithoutType_RemovesIt()
    {
        _appointment.AppointmentTypeId = GivenType().Id;

        await _sut.Handle(CommandWithType(null), CancellationToken.None);

        _appointment.AppointmentTypeId.Should().BeNull();
        await _appointments.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task Handle_WithAnotherInactiveType_ThrowsConflictWithoutSaving()
    {
        await ShouldConflict(CommandWithType(GivenType(isActive: false).Id), "*type is inactive*");

        _appointment.AppointmentTypeId.Should().BeNull();
    }

    [Test]
    public async Task Handle_WithUnknownType_ThrowsNotFoundWithoutSaving()
    {
        var act = () => _sut.Handle(CommandWithType(Guid.NewGuid()), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
        _appointment.AppointmentTypeId.Should().BeNull();
        await _appointments.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    private RescheduleAppointmentCommand CommandWithType(Guid? typeId) =>
        Builders.RescheduleAppointmentCommand(_appointment.Id, appointmentTypeId: typeId);

    private AppointmentType GivenType(bool isActive = true)
    {
        var type = Builders.AppointmentType(isActive: isActive);
        _types.GetByIdAsync(type.Id, Arg.Any<CancellationToken>()).Returns(type);
        return type;
    }

    private RescheduleAppointmentCommand Command(DateTime startsAt, int durationMinutes = 30) =>
        Builders.RescheduleAppointmentCommand(_appointment.Id, startsAt, durationMinutes);

    private void GivenExisting(params Appointment[] existing) =>
        _appointments.GetByDoctorAndDateAsync(
                Arg.Any<Guid>(), Arg.Any<DateOnly>(), Arg.Any<CancellationToken>())
            .Returns(existing.ToList());

    private void GivenAvailability(DoctorWorkingPeriod[]? periods = null, DoctorTimeOff[]? timeOff = null)
    {
        _availability.GetWorkingPeriodsAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns((periods ?? []).ToList());
        _availability.GetTimeOffAsync(
                Arg.Any<Guid>(), Arg.Any<DateTime>(), Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
            .Returns((timeOff ?? []).ToList());
    }

    private async Task ShouldConflict(RescheduleAppointmentCommand command, string message)
    {
        var act = () => _sut.Handle(command, CancellationToken.None);

        await act.Should().ThrowAsync<ConflictException>().WithMessage(message);
        _appointment.StartsAt.Should().Be(Builders.FutureStart);
        await _appointments.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
