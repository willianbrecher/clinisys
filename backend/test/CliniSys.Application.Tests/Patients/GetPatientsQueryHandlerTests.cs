using CliniSys.Application.Common.Interfaces.Repositories;
using CliniSys.Application.Common.Models;
using CliniSys.Application.Queries.Patients.GetPatients;
using CliniSys.Application.Tests.TestSupport;
using CliniSys.Domain.Entities;
using FluentAssertions;
using FluentValidation;
using NSubstitute;

namespace CliniSys.Application.Tests.Patients;

[TestFixture]
public class GetPatientsQueryHandlerTests
{
    private IPatientRepository _repo = null!;
    private GetPatientsQueryHandler _sut = null!;

    [SetUp]
    public void SetUp()
    {
        _repo = Substitute.For<IPatientRepository>();
        _sut = new GetPatientsQueryHandler(_repo);
    }

    [Test]
    public async Task Handle_ForwardsQueryAndMapsThePage()
    {
        var plan = Builders.HealthPlan(name: "Unimed");
        var item = Builders.Patient(healthPlan: plan, healthPlanNumber: "12345");
        _repo.GetPagedAsync("ana", 2, 100, Arg.Any<CancellationToken>())
            .Returns(new PagedResult<Patient>([item], 2, 100, 101, 2));

        var result = await _sut.Handle(new GetPatientsQuery("ana", 2, 100), CancellationToken.None);

        result.Items.Should().Equal(new PatientModel(
            item.Id, item.FullName, item.DateOfBirth, item.Phone, item.Email, item.Notes, true,
            plan.Id, "Unimed", "12345", true));
        result.Page.Should().Be(2);
        result.PageSize.Should().Be(100);
        result.TotalCount.Should().Be(101);
        result.TotalPages.Should().Be(2);
    }

    [Test]
    public async Task Handle_WhenPageSizeExceeds100_ThrowsValidationWithoutQuerying()
    {
        var act = () => _sut.Handle(new GetPatientsQuery(PageSize: 101), CancellationToken.None);

        await act.Should().ThrowAsync<ValidationException>();
        await _repo.DidNotReceiveWithAnyArgs().GetPagedAsync(default, default, default, default);
    }
}
