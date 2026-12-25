using CliniSys.Application.Commands.HealthPlans.CreateHealthPlan;
using CliniSys.Application.Common.Interfaces.Repositories;
using CliniSys.Domain.Entities;
using FluentAssertions;
using NSubstitute;

namespace CliniSys.Application.Tests.HealthPlans;

[TestFixture]
public class CreateHealthPlanCommandHandlerTests
{
    [Test]
    public async Task Handle_SavesActivePlanAndReturnsItsId()
    {
        var repo = Substitute.For<IHealthPlanRepository>();
        HealthPlan? added = null;
        await repo.AddAsync(Arg.Do<HealthPlan>(p => added = p), Arg.Any<CancellationToken>());
        var sut = new CreateHealthPlanCommandHandler(repo);

        var id = await sut.Handle(new CreateHealthPlanCommand("Unimed", "Regional"), CancellationToken.None);

        id.Should().NotBeEmpty();
        added.Should().BeEquivalentTo(
            new HealthPlan { Id = id, Name = "Unimed", Notes = "Regional", IsActive = true });
        await repo.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
