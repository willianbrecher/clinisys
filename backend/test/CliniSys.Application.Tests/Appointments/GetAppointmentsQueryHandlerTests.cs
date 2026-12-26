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
        var appointment = Builders.Appointment();
        appointment.Patient = Builders.Patient();
        appointment.Doctor = Builders.Doctor();
        var repo = Substitute.For<IAppointmentRepository>();
        repo.GetPagedAsync(
                Arg.Any<Guid?>(), Arg.Any<Guid?>(), Arg.Any<DateOnly?>(),
                Arg.Any<DateTime?>(), Arg.Any<DateTime?>(), Arg.Any<AppointmentStatus?>(),
                Arg.Any<int>(), Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(new PagedResult<Appointment>([appointment], 1, 20, 1, 1));
        var sut = new GetAppointmentsQueryHandler(repo);

        var result = await sut.Handle(
            new GetAppointmentsQuery(null, null, null, null, null, null, 1, 20), CancellationToken.None);

        // DateTime equality ignores Kind, so it has to be asserted separately.
        var item = result.Items.Should().ContainSingle().Subject;
        item.StartsAt.Should().Be(Builders.FutureStart);
        item.StartsAt.Kind.Should().Be(DateTimeKind.Unspecified);
        item.CreatedAt.Kind.Should().Be(DateTimeKind.Utc);
    }
}
