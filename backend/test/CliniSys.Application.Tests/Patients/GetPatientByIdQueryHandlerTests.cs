using CliniSys.Application.Common.Interfaces.Repositories;
using CliniSys.Application.Queries.Patients.GetPatientById;
using CliniSys.Application.Queries.Patients.GetPatients;
using CliniSys.Application.Tests.TestSupport;
using CliniSys.Domain.Entities;
using FluentAssertions;
using NSubstitute;
using NSubstitute.ReturnsExtensions;

namespace CliniSys.Application.Tests.Patients;

[TestFixture]
public class GetPatientByIdQueryHandlerTests
{
    private IPatientRepository _repo = null!;
    private GetPatientByIdQueryHandler _sut = null!;

    [SetUp]
    public void SetUp()
    {
        _repo = Substitute.For<IPatientRepository>();
        _sut = new GetPatientByIdQueryHandler(_repo);
    }

    [Test]
    public async Task Handle_WhenPatientExists_MapsItWithHealthPlanName()
    {
        var plan = Builders.HealthPlan(name: "Unimed");
        var patient = Builders.Patient(healthPlan: plan, healthPlanNumber: "12345");
        GivenPatient(patient);

        var result = await _sut.Handle(new GetPatientByIdQuery(patient.Id), CancellationToken.None);

        result.Should().Be(new PatientModel(
            patient.Id, patient.FullName, patient.DateOfBirth, patient.Phone, patient.Email,
            patient.Notes, true, plan.Id, "Unimed", "12345", true));
    }

    [Test]
    public async Task Handle_WhenPatientHasNoHealthPlan_LeavesHealthPlanFieldsNull()
    {
        var patient = Builders.Patient();
        GivenPatient(patient);

        var result = await _sut.Handle(new GetPatientByIdQuery(patient.Id), CancellationToken.None);

        result!.HealthPlanId.Should().BeNull();
        result.HealthPlanName.Should().BeNull();
    }

    [Test]
    public async Task Handle_NeverReadsThePagedList()
    {
        await _sut.Handle(new GetPatientByIdQuery(Guid.NewGuid()), CancellationToken.None);

        await _repo.DidNotReceiveWithAnyArgs().GetPagedAsync(default, default, default, default);
    }

    private void GivenPatient(Patient patient) =>
        _repo.GetByIdWithHealthPlanAsync(patient.Id, Arg.Any<CancellationToken>()).Returns(patient);


    [Test]
    public async Task Handle_WhenPatientIsMissing_ReturnsNull()
    {
        _repo.GetByIdWithHealthPlanAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).ReturnsNull();

        var result = await _sut.Handle(new GetPatientByIdQuery(Guid.NewGuid()), CancellationToken.None);

        result.Should().BeNull();
    }
}
