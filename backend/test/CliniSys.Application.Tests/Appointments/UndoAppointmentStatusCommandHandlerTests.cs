using CliniSys.Application.Commands.Appointments.UndoAppointmentStatus;
using CliniSys.Application.Common.Exceptions;
using CliniSys.Application.Common.Interfaces.Repositories;
using CliniSys.Application.Tests.TestSupport;
using CliniSys.Domain.Entities;
using CliniSys.Domain.Enums;
using FluentAssertions;
using NSubstitute;
using static CliniSys.Domain.Enums.AppointmentStatus;

namespace CliniSys.Application.Tests.Appointments;

[TestFixture]
public class UndoAppointmentStatusCommandHandlerTests
{
    private static readonly DateTime Earlier = new(2099, 6, 1, 12, 0, 0, DateTimeKind.Utc);

    private IAppointmentRepository _repo = null!;
    private UndoAppointmentStatusCommandHandler _sut = null!;

    [SetUp]
    public void SetUp()
    {
        _repo = Substitute.For<IAppointmentRepository>();
        _sut = new UndoAppointmentStatusCommandHandler(_repo);
    }

    [TestCase(Scheduled)]
    [TestCase(Confirmed)]
    public async Task Handle_UndoingEachStep_GoesBackToTheOriginalStatus(AppointmentStatus original)
    {
        var appointment = Given(InProgress, original, arrived: true);

        await Undo(appointment, InProgress);
        (appointment.Status, appointment.ArrivedAt, appointment.VisitStartedAt).Should().Be((Arrived, Earlier, null));
        await Undo(appointment, Arrived);

        (appointment.Status, appointment.ArrivedAt, appointment.StatusBeforeVisit).Should().Be((original, null, null));
        await _repo.Received(2).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [TestCase(Scheduled)]
    [TestCase(Confirmed)]
    public async Task Handle_UndoingAStartWithoutCheckIn_GoesBackToTheOriginalStatus(AppointmentStatus original)
    {
        var appointment = Given(InProgress, original, arrived: false);

        await Undo(appointment, InProgress);

        (appointment.Status, appointment.VisitStartedAt, appointment.StatusBeforeVisit).Should().Be((original, null, null));
    }

    [Test]
    public async Task Handle_WhenRepeated_GoesBackOnlyOneStep()
    {
        var appointment = Given(InProgress, Scheduled, arrived: true);
        await Undo(appointment, InProgress);

        var act = () => Undo(appointment, InProgress);

        await act.Should().ThrowAsync<ConflictException>().WithMessage("*has changed*");
        appointment.Status.Should().Be(Arrived);
        await _repo.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [TestCase(Scheduled)]
    [TestCase(Confirmed)]
    [TestCase(Completed)]
    [TestCase(Cancelled)]
    [TestCase(NoShow)]
    public async Task Handle_ForAnyOtherStatus_ThrowsConflict(AppointmentStatus status)
    {
        var appointment = Given(status, Scheduled, arrived: true);

        var act = () => Undo(appointment, status);

        await act.Should().ThrowAsync<ConflictException>();
        appointment.Status.Should().Be(status);
        appointment.ArrivedAt.Should().Be(Earlier);
    }

    [TestCase(InProgress, true)]
    [TestCase(Arrived, false)]
    public async Task Handle_AsTheDoctor_OnlyUndoesTheStart(AppointmentStatus status, bool allowed)
    {
        var appointment = Given(status, Scheduled, arrived: true);

        var act = () => Undo(appointment, status, appointment.DoctorId);

        if (allowed) await act.Should().NotThrowAsync();
        else await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Test]
    public async Task Handle_AsAnotherDoctor_ThrowsForbidden()
    {
        var appointment = Given(InProgress, Scheduled, arrived: true);

        var act = () => Undo(appointment, InProgress, Guid.NewGuid());

        await act.Should().ThrowAsync<ForbiddenException>();
        appointment.Status.Should().Be(InProgress);
    }

    [Test]
    public async Task Handle_WhenAppointmentIsMissing_ThrowsNotFound()
    {
        var act = () => _sut.Handle(new UndoAppointmentStatusCommand(Guid.NewGuid(), Arrived, null), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    private Appointment Given(AppointmentStatus status, AppointmentStatus original, bool arrived)
    {
        var appointment = Builders.Appointment(status: status);
        appointment.StatusBeforeVisit = original;
        appointment.ArrivedAt = arrived ? Earlier : null;
        appointment.VisitStartedAt = status == InProgress ? Earlier.AddMinutes(10) : null;
        _repo.GetByIdAsync(appointment.Id, Arg.Any<CancellationToken>()).Returns(appointment);
        return appointment;
    }

    private Task Undo(Appointment appointment, AppointmentStatus status, Guid? doctorId = null) =>
        _sut.Handle(new UndoAppointmentStatusCommand(appointment.Id, status, doctorId), CancellationToken.None);
}
