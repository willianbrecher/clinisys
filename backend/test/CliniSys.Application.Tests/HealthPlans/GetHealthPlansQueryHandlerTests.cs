using CliniSys.Application.Common.Interfaces.Repositories;
using CliniSys.Application.Common.Models;
using CliniSys.Application.Queries.HealthPlans.GetHealthPlans;
using CliniSys.Application.Tests.TestSupport;
using CliniSys.Domain.Entities;
using FluentAssertions;
using FluentValidation;
using NSubstitute;

namespace CliniSys.Application.Tests.HealthPlans;

[TestFixture]
public class GetHealthPlansQueryHandlerTests
{
    private IHealthPlanRepository _repo = null!;
    private GetHealthPlansQueryHandler _sut = null!;

    [SetUp]
    public void SetUp()
    {
        _repo = Substitute.For<IHealthPlanRepository>();
        _sut = new GetHealthPlansQueryHandler(_repo);
    }

    [Test]
    public async Task Handle_ForwardsQueryAndMapsThePage()
    {
        var item = Builders.HealthPlan(notes: "Regional");
        _repo.GetPagedAsync("ana", 2, 100, Arg.Any<CancellationToken>())
            .Returns(new PagedResult<HealthPlan>([item], 2, 100, 101, 2));

        var result = await _sut.Handle(new GetHealthPlansQuery("ana", 2, 100), CancellationToken.None);

        result.Items.Should().Equal(new HealthPlanModel(
            item.Id, item.Name, "Regional", true));
        result.Page.Should().Be(2);
        result.PageSize.Should().Be(100);
        result.TotalCount.Should().Be(101);
        result.TotalPages.Should().Be(2);
    }

    [Test]
    public async Task Handle_WhenPageSizeExceeds100_ThrowsValidationWithoutQuerying()
    {
        var act = () => _sut.Handle(new GetHealthPlansQuery(PageSize: 101), CancellationToken.None);

        await act.Should().ThrowAsync<ValidationException>();
        await _repo.DidNotReceiveWithAnyArgs().GetPagedAsync(default, default, default, default);
    }
}
