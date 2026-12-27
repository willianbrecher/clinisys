using CliniSys.Application.Commands.Appointments.UpdateAppointmentStatus;
using CliniSys.Application.Common.Exceptions;
using CliniSys.Application.Common.Interfaces;
using CliniSys.Application.Common.Interfaces.Repositories;
using CliniSys.Application.Tests.TestSupport;
using CliniSys.Domain.Entities;
using CliniSys.Domain.Enums;
using FluentAssertions;
using NSubstitute;
using static CliniSys.Domain.Enums.AppointmentStatus;

namespace CliniSys.Application.Tests.Appointments;

[TestFixture]
public class UpdateAppointmentStatusCommandHandlerTests
{
    private static readonly DateTimeOffset Now = new(2099, 6, 1, 12, 0, 0, TimeSpan.Zero);

    private static readonly (AppointmentStatus From, AppointmentStatus To)[] AllowedChanges =
    [
        (Scheduled, Confirmed), (Scheduled, Arrived), (Scheduled, InProgress),
        (Scheduled, Completed), (Scheduled, Cancelled), (Scheduled, NoShow),
        (Confirmed, Arrived), (Confirmed, InProgress),
        (Confirmed, Completed), (Confirmed, Cancelled), (Confirmed, NoShow),
        (Arrived, InProgress), (Arrived, Completed), (Arrived, Cancelled),
        (InProgress, Completed),
    ];

    private static readonly (AppointmentStatus From, AppointmentStatus To)[] AllPairs =
        (from f in Enum.GetValues<AppointmentStatus>()
         from t in Enum.GetValues<AppointmentStatus>()
         select (f, t)).ToArray();

    private static IEnumerable<TestCaseData> Allowed() =>
        AllowedChanges.Select(p => new TestCaseData(p.From, p.To));

    private static IEnumerable<TestCaseData> Rejected() =>
        AllPairs.Where(p => p.From != p.To && !AllowedChanges.Contains(p)).Select(p => new TestCaseData(p.From, p.To));

    private IAppointmentRepository _repo = null!;
    private IClinicClock _clock = null!;
    private UpdateAppointmentStatusCommandHandler _sut = null!;

    [SetUp]
    public void SetUp()
    {
        _repo = Substitute.For<IAppointmentRepository>();
        _clock = Substitute.For<IClinicClock>();
        GivenClinicDate(Builders.FutureStart);
        _sut = new UpdateAppointmentStatusCommandHandler(_repo, _clock, new FixedTimeProvider(Now));
    }

    [TestCaseSource(nameof(Allowed))]
    public async Task Handle_WhenTransitionAllowed_UpdatesAndSaves(AppointmentStatus from, AppointmentStatus to)
    {
        var appointment = Given(from);

        await Change(appointment, to);

        appointment.Status.Should().Be(to);
        _repo.Received(1).Update(appointment);
        await _repo.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [TestCaseSource(nameof(Rejected))]
    public async Task Handle_WhenTransitionRejected_ThrowsConflictWithoutSaving(
        AppointmentStatus from, AppointmentStatus to)
    {
        var appointment = Given(from);

        var act = () => Change(appointment, to);

        await act.Should().ThrowAsync<ConflictException>();
        appointment.Status.Should().Be(from);
        await ShouldNotSave();
    }

    [Test]
    public async Task Handle_WhenStatusIsTheSame_ChangesNothing([Values] AppointmentStatus status)
    {
        var appointment = Given(status);

        await Change(appointment, status);

        appointment.ArrivedAt.Should().BeNull();
        appointment.VisitStartedAt.Should().BeNull();
        await ShouldNotSave();
    }

    [Test]
    public async Task Handle_FullVisit_RecordsEachTime()
    {
        var appointment = Given(Confirmed);

        await Change(appointment, Arrived);
        (appointment.ArrivedAt, appointment.VisitStartedAt, appointment.VisitEndedAt)
            .Should().Be((Now.UtcDateTime, null, null));
        await Change(appointment, InProgress);
        (appointment.VisitStartedAt, appointment.VisitEndedAt).Should().Be((Now.UtcDateTime, null));
        await Change(appointment, Completed);

        appointment.VisitEndedAt.Should().Be(Now.UtcDateTime);
        appointment.StatusBeforeVisit.Should().Be(Confirmed);
    }

    [TestCase(Scheduled)]
    [TestCase(Confirmed)]
    [TestCase(Arrived)]
    public async Task Handle_CompletingWithoutStarting_RecordsNoVisitTimes(AppointmentStatus from)
    {
        var appointment = Given(from);

        await Change(appointment, Completed);

        appointment.VisitStartedAt.Should().BeNull();
        appointment.VisitEndedAt.Should().BeNull();
    }

    [Test]
    public async Task Handle_OnAnotherDay_OnlyRejectsCheckInAndStart(
        [Values(-1, 1)] int days, [Values(Arrived, InProgress, Completed, NoShow)] AppointmentStatus to)
    {
        GivenClinicDate(Builders.FutureStart.AddDays(days));
        var appointment = Given(Scheduled);

        var act = () => Change(appointment, to);

        if (to is Arrived or InProgress) await act.Should().ThrowAsync<ConflictException>().WithMessage("*on the day*");
        else await act.Should().NotThrowAsync();
    }

    [TestCase(Scheduled, InProgress, true)]
    [TestCase(Arrived, InProgress, true)]
    [TestCase(InProgress, Completed, true)]
    [TestCase(Scheduled, Completed, true)]
    [TestCase(Scheduled, Arrived, false)]
    [TestCase(Scheduled, Confirmed, false)]
    [TestCase(Scheduled, Cancelled, false)]
    [TestCase(Scheduled, NoShow, false)]
    public async Task Handle_AsTheDoctor_OnlyStartsAndFinishes(AppointmentStatus from, AppointmentStatus to, bool allowed)
    {
        var appointment = Given(from);

        var act = () => Change(appointment, to, appointment.DoctorId);

        if (allowed) await act.Should().NotThrowAsync();
        else await act.Should().ThrowAsync<ForbiddenException>();
        appointment.Status.Should().Be(allowed ? to : from);
    }

    [Test]
    public async Task Handle_AsAnotherDoctor_ThrowsForbiddenForEveryStatus([Values] AppointmentStatus to)
    {
        var appointment = Given(Scheduled);

        var act = () => Change(appointment, to, Guid.NewGuid());

        await act.Should().ThrowAsync<ForbiddenException>();
        appointment.Status.Should().Be(Scheduled);
        await ShouldNotSave();
    }

    [Test]
    public async Task Handle_WhenAppointmentIsMissing_ThrowsNotFound()
    {
        var act = () => _sut.Handle(
            new UpdateAppointmentStatusCommand(Guid.NewGuid(), Confirmed, null), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
        await ShouldNotSave();
    }

    private Appointment Given(AppointmentStatus status)
    {
        var appointment = Builders.Appointment(status: status);
        _repo.GetByIdAsync(appointment.Id, Arg.Any<CancellationToken>()).Returns(appointment);
        return appointment;
    }

    private void GivenClinicDate(DateTime now) =>
        _clock.GetLocalNowAsync(Arg.Any<CancellationToken>()).Returns(now);

    private Task Change(Appointment appointment, AppointmentStatus to, Guid? doctorId = null) =>
        _sut.Handle(new UpdateAppointmentStatusCommand(appointment.Id, to, doctorId), CancellationToken.None);

    private Task ShouldNotSave() => _repo.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
}
