using CliniSys.Application.Commands.HealthPlans.UpdateHealthPlan;
using CliniSys.Application.Common.Exceptions;
using CliniSys.Application.Common.Interfaces.Repositories;
using CliniSys.Application.Tests.TestSupport;
using FluentAssertions;
using NSubstitute;
using NSubstitute.ReturnsExtensions;

namespace CliniSys.Application.Tests.HealthPlans;

[TestFixture]
public class UpdateHealthPlanCommandHandlerTests
{
    private IHealthPlanRepository _repo = null!;
    private UpdateHealthPlanCommandHandler _sut = null!;

    [SetUp]
    public void SetUp()
    {
        _repo = Substitute.For<IHealthPlanRepository>();
        _sut = new UpdateHealthPlanCommandHandler(_repo);
    }

    [Test]
    public async Task Handle_WhenFound_UpdatesAndSaves()
    {
        var entity = Builders.HealthPlan();
        _repo.GetByIdAsync(entity.Id, Arg.Any<CancellationToken>()).Returns(entity);

        await _sut.Handle(new UpdateHealthPlanCommand(entity.Id, "Unimed", "Regional"), CancellationToken.None);

        entity.Name.Should().Be("Unimed");
        entity.Notes.Should().Be("Regional");
        _repo.Received(1).Update(entity);
        await _repo.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task Handle_WhenMissing_ThrowsNotFoundWithoutSaving()
    {
        _repo.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).ReturnsNull();

        var act = () => _sut.Handle(new UpdateHealthPlanCommand(Guid.NewGuid(), "Unimed", null), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
        await _repo.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
