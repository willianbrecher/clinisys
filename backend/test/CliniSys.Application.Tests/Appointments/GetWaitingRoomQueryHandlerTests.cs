using CliniSys.Application.Common.Interfaces;
using CliniSys.Application.Common.Interfaces.Repositories;
using CliniSys.Application.Queries.Appointments.GetWaitingRoom;
using CliniSys.Application.Tests.TestSupport;
using CliniSys.Domain.Entities;
using CliniSys.Domain.Enums;
using FluentAssertions;
using NSubstitute;

namespace CliniSys.Application.Tests.Appointments;

[TestFixture]
public class GetWaitingRoomQueryHandlerTests
{
    private static readonly DateTimeOffset Now = new(2099, 6, 1, 23, 30, 0, TimeSpan.Zero);

    [Test]
    public async Task Handle_UsesTheClinicDateAndTheDoctorAndKeepsTheOrder()
    {
        var doctorId = Guid.NewGuid();
        Appointment first = Arrived(5), second = Arrived(90);
        var (sut, repo) = Sut(new DateTime(2099, 6, 2, 8, 30, 0));
        repo.GetInClinicAsync(new DateOnly(2099, 6, 2), doctorId, Arg.Any<CancellationToken>()).Returns([first, second]);

        var result = await sut.Handle(new GetWaitingRoomQuery(doctorId), CancellationToken.None);

        result.Date.Should().Be(new DateOnly(2099, 6, 2));
        result.Items.Select(i => (i.Appointment.Id, i.Minutes)).Should().Equal((first.Id, 5), (second.Id, 90));
    }

    [TestCase(119, 1)]
    [TestCase(59, 0)]
    [TestCase(-30, 0)]
    public async Task Handle_ReturnsWholeMinutesAndNeverNegative(int secondsAgo, int expected)
    {
        var appointment = Arrived(0);
        appointment.ArrivedAt = Now.UtcDateTime.AddSeconds(-secondsAgo);

        (await Minutes(appointment)).Should().Be(expected);
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task Handle_OnceTheVisitStarted_CountsFromTheStart(bool checkedIn)
    {
        var appointment = Arrived(60);
        if (!checkedIn) appointment.ArrivedAt = null;
        appointment.Status = AppointmentStatus.InProgress;
        appointment.VisitStartedAt = Now.UtcDateTime.AddMinutes(-7);

        (await Minutes(appointment)).Should().Be(7);
    }

    private static async Task<int> Minutes(Appointment appointment)
    {
        var (sut, repo) = Sut(Now.DateTime);
        repo.GetInClinicAsync(Arg.Any<DateOnly>(), null, Arg.Any<CancellationToken>()).Returns([appointment]);
        return (await sut.Handle(new GetWaitingRoomQuery(null), CancellationToken.None)).Items.Single().Minutes;
    }

    private static (GetWaitingRoomQueryHandler, IAppointmentRepository) Sut(DateTime clinicNow)
    {
        var repo = Substitute.For<IAppointmentRepository>();
        var clock = Substitute.For<IClinicClock>();
        clock.GetLocalNowAsync(Arg.Any<CancellationToken>()).Returns(clinicNow);
        return (new GetWaitingRoomQueryHandler(
            repo, Substitute.For<IAppointmentReminderRepository>(), clock, new FixedTimeProvider(Now)), repo);
    }

    private static Appointment Arrived(int minutesAgo)
    {
        var appointment = Builders.Appointment(status: AppointmentStatus.Arrived);
        appointment.Patient = Builders.Patient();
        appointment.Doctor = Builders.Doctor();
        appointment.ArrivedAt = Now.UtcDateTime.AddMinutes(-minutesAgo);
        return appointment;
    }
}
