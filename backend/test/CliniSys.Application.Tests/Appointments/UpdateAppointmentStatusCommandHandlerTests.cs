using CliniSys.Application.Commands.Appointments.UpdateAppointmentStatus;
using CliniSys.Application.Common.Exceptions;
using CliniSys.Application.Common.Interfaces.Repositories;
using CliniSys.Application.Tests.TestSupport;
using CliniSys.Domain.Enums;
using FluentAssertions;
using NSubstitute;
using static CliniSys.Domain.Enums.AppointmentStatus;

namespace CliniSys.Application.Tests.Appointments;

[TestFixture]
public class UpdateAppointmentStatusCommandHandlerTests
{
    private static readonly (AppointmentStatus From, AppointmentStatus To)[] AllowedChanges =
    [
        (Scheduled, Confirmed), (Scheduled, Completed), (Scheduled, Cancelled), (Scheduled, NoShow),
        (Confirmed, Completed), (Confirmed, Cancelled), (Confirmed, NoShow),
    ];

    private static readonly (AppointmentStatus From, AppointmentStatus To)[] AllPairs =
        (from f in Enum.GetValues<AppointmentStatus>()
         from t in Enum.GetValues<AppointmentStatus>()
         select (f, t)).ToArray();

    private static IEnumerable<TestCaseData> Allowed() =>
        AllPairs.Where(IsAllowed).Select(p => new TestCaseData(p.From, p.To));

    private static IEnumerable<TestCaseData> Rejected() =>
        AllPairs.Where(p => !IsAllowed(p)).Select(p => new TestCaseData(p.From, p.To));

    private static bool IsAllowed((AppointmentStatus From, AppointmentStatus To) pair) =>
        pair.From == pair.To || AllowedChanges.Contains(pair);

    private IAppointmentRepository _repo = null!;
    private UpdateAppointmentStatusCommandHandler _sut = null!;

    [SetUp]
    public void SetUp()
    {
        _repo = Substitute.For<IAppointmentRepository>();
        _sut = new UpdateAppointmentStatusCommandHandler(_repo);
    }

    [TestCaseSource(nameof(Allowed))]
    public async Task Handle_WhenTransitionAllowed_UpdatesAndSaves(AppointmentStatus from, AppointmentStatus to)
    {
        var appointment = Builders.Appointment(status: from);
        _repo.GetByIdAsync(appointment.Id, Arg.Any<CancellationToken>()).Returns(appointment);

        await _sut.Handle(new UpdateAppointmentStatusCommand(appointment.Id, to), CancellationToken.None);

        appointment.Status.Should().Be(to);
        _repo.Received(1).Update(appointment);
        await _repo.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [TestCaseSource(nameof(Rejected))]
    public async Task Handle_WhenTransitionRejected_ThrowsConflictWithoutSaving(
        AppointmentStatus from, AppointmentStatus to)
    {
        var appointment = Builders.Appointment(status: from);
        _repo.GetByIdAsync(appointment.Id, Arg.Any<CancellationToken>()).Returns(appointment);

        var act = () => _sut.Handle(
            new UpdateAppointmentStatusCommand(appointment.Id, to), CancellationToken.None);

        await act.Should().ThrowAsync<ConflictException>();
        appointment.Status.Should().Be(from);
        await _repo.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task Handle_WhenAppointmentIsMissing_ThrowsNotFound()
    {
        var act = () => _sut.Handle(
            new UpdateAppointmentStatusCommand(Guid.NewGuid(), Confirmed), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
        await _repo.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
