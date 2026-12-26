using CliniSys.Application.Common.Interfaces.Repositories;
using CliniSys.Application.Queries.Doctors.GetDoctorById;
using CliniSys.Application.Queries.Doctors.GetDoctors;
using CliniSys.Application.Tests.TestSupport;
using FluentAssertions;
using NSubstitute;
using NSubstitute.ReturnsExtensions;

namespace CliniSys.Application.Tests.Doctors;

[TestFixture]
public class GetDoctorByIdQueryHandlerTests
{
    private IDoctorRepository _repo = null!;
    private GetDoctorByIdQueryHandler _sut = null!;

    [SetUp]
    public void SetUp()
    {
        _repo = Substitute.For<IDoctorRepository>();
        _sut = new GetDoctorByIdQueryHandler(_repo);
    }

    [Test]
    public async Task Handle_WhenDoctorExists_MapsItWithUserData()
    {
        var doctor = Builders.Doctor();
        _repo.GetByIdWithUserAsync(doctor.Id, Arg.Any<CancellationToken>()).Returns(doctor);

        var result = await _sut.Handle(new GetDoctorByIdQuery(doctor.Id), CancellationToken.None);

        result.Should().Be(new DoctorModel(
            doctor.Id, doctor.UserId, "Dr. Bruno Reis", "bruno@example.com", "Cardiology", true));
    }

    [Test]
    public async Task Handle_NeverReadsThePagedList()
    {
        await _sut.Handle(new GetDoctorByIdQuery(Guid.NewGuid()), CancellationToken.None);

        await _repo.DidNotReceiveWithAnyArgs().GetPagedAsync(default, default, default);
    }


    [Test]
    public async Task Handle_WhenDoctorIsMissing_ReturnsNull()
    {
        _repo.GetByIdWithUserAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).ReturnsNull();

        var result = await _sut.Handle(new GetDoctorByIdQuery(Guid.NewGuid()), CancellationToken.None);

        result.Should().BeNull();
    }
}
