using CliniSys.Application.Common.Interfaces.Repositories;
using CliniSys.Application.Common.Models;
using CliniSys.Application.Queries.Doctors.GetDoctors;
using CliniSys.Application.Tests.TestSupport;
using CliniSys.Domain.Entities;
using FluentAssertions;
using FluentValidation;
using NSubstitute;

namespace CliniSys.Application.Tests.Doctors;

[TestFixture]
public class GetDoctorsQueryHandlerTests
{
    private IDoctorRepository _repo = null!;
    private GetDoctorsQueryHandler _sut = null!;

    [SetUp]
    public void SetUp()
    {
        _repo = Substitute.For<IDoctorRepository>();
        _sut = new GetDoctorsQueryHandler(_repo);
    }

    [Test]
    public async Task Handle_ForwardsQueryAndMapsThePage()
    {
        var item = Builders.Doctor();
        _repo.GetPagedAsync(2, 100, Arg.Any<CancellationToken>())
            .Returns(new PagedResult<Doctor>([item], 2, 100, 101, 2));

        var result = await _sut.Handle(new GetDoctorsQuery(2, 100), CancellationToken.None);

        result.Items.Should().Equal(new DoctorModel(
            item.Id, item.UserId, "Dr. Bruno Reis", "bruno@example.com", "Cardiology", true));
        result.Page.Should().Be(2);
        result.PageSize.Should().Be(100);
        result.TotalCount.Should().Be(101);
        result.TotalPages.Should().Be(2);
    }

    [Test]
    public async Task Handle_WhenPageSizeExceeds100_ThrowsValidationWithoutQuerying()
    {
        var act = () => _sut.Handle(new GetDoctorsQuery(PageSize: 101), CancellationToken.None);

        await act.Should().ThrowAsync<ValidationException>();
        await _repo.DidNotReceiveWithAnyArgs().GetPagedAsync(default, default, default);
    }
}
