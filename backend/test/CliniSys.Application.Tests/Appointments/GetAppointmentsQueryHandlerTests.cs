using CliniSys.Application.Common.Interfaces.Repositories;
using CliniSys.Application.Common.Models;
using CliniSys.Application.Queries.Appointments.GetAppointments;
using CliniSys.Application.Tests.TestSupport;
using CliniSys.Domain.Entities;
using CliniSys.Domain.Enums;
using FluentAssertions;
using NSubstitute;

namespace CliniSys.Application.Tests.Appointments;

[TestFixture]
public class GetAppointmentsQueryHandlerTests
{
    [Test]
    public async Task Handle_ReturnsStartsAtAsWallClockTimeWithoutUtcKind()
    {
        var appointment = Appointment();
        var repo = Substitute.For<IAppointmentRepository>();
        repo.GetPagedAsync(
                Arg.Any<Guid?>(), Arg.Any<Guid?>(), Arg.Any<DateOnly?>(),
                Arg.Any<DateTime?>(), Arg.Any<DateTime?>(), Arg.Any<AppointmentStatus?>(), Arg.Any<Guid?>(),
                Arg.Any<int>(), Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(new PagedResult<Appointment>([appointment], 1, 20, 1, 1));
        var sut = new GetAppointmentsQueryHandler(repo, Substitute.For<IAppointmentReminderRepository>());

        var result = await sut.Handle(
            new GetAppointmentsQuery(null, null, null, null, null, null, 1, 20), CancellationToken.None);

        // DateTime equality ignores Kind, so it has to be asserted separately.
        var item = result.Items.Should().ContainSingle().Subject;
        item.StartsAt.Should().Be(Builders.FutureStart);
        item.StartsAt.Kind.Should().Be(DateTimeKind.Unspecified);
        item.CreatedAt.Kind.Should().Be(DateTimeKind.Utc);
    }

    [Test]
    public async Task Handle_FiltersByTypeAndReturnsItsDetails()
    {
        var type = Builders.AppointmentType();
        var typed = Appointment();
        typed.AppointmentTypeId = type.Id;
        typed.AppointmentType = type;
        var repo = Substitute.For<IAppointmentRepository>();
        repo.GetPagedAsync(null, null, null, null, null, null, type.Id, 1, 20, Arg.Any<CancellationToken>())
            .Returns(new PagedResult<Appointment>([typed, Appointment()], 1, 20, 2, 1));

        var result = await new GetAppointmentsQueryHandler(repo, Substitute.For<IAppointmentReminderRepository>()).Handle(
            new GetAppointmentsQuery(AppointmentTypeId: type.Id), CancellationToken.None);

        result.Items.Select(a => (a.AppointmentTypeId, a.AppointmentTypeName, a.AppointmentTypeColor))
            .Should().Equal((type.Id, type.Name, type.Color), (null, null, null));
    }

    [Test]
    public async Task Handle_ReturnsTheReminderOfEachAppointment()
    {
        Appointment reminded = Appointment(), other = Appointment();
        var repo = Substitute.For<IAppointmentRepository>();
        repo.GetPagedAsync(null, null, null, null, null, null, null, 1, 20, Arg.Any<CancellationToken>())
            .Returns(new PagedResult<Appointment>([reminded, other], 1, 20, 2, 1));
        var updatedAt = new DateTime(2099, 5, 31, 12, 0, 0, DateTimeKind.Utc);
        var reminders = Substitute.For<IAppointmentReminderRepository>();
        reminders.GetCurrentAsync(
                Arg.Is<IReadOnlyCollection<Guid>>(ids => ids.SequenceEqual(new[] { reminded.Id, other.Id })),
                Arg.Any<CancellationToken>())
            .Returns(new Dictionary<Guid, AppointmentReminder>
            {
                [reminded.Id] = new()
                {
                    Status = ReminderStatus.Skipped, Reason = ReminderReason.NoEmail, UpdatedAt = updatedAt
                }
            });

        var result = await new GetAppointmentsQueryHandler(repo, reminders).Handle(
            new GetAppointmentsQuery(), CancellationToken.None);

        result.Items.Select(a => (a.ReminderStatus, a.ReminderReason, a.ReminderUpdatedAt)).Should().Equal(
            (ReminderStatus.Skipped, ReminderReason.NoEmail, updatedAt), (null, null, null));
    }

    private static Appointment Appointment()
    {
        var appointment = Builders.Appointment();
        appointment.Patient = Builders.Patient();
        appointment.Doctor = Builders.Doctor();
        return appointment;
    }
}
