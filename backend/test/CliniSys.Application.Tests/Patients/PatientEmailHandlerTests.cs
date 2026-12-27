using CliniSys.Application.Commands.Patients.CreatePatient;
using CliniSys.Application.Commands.Patients.UpdatePatient;
using CliniSys.Application.Common.Interfaces.Repositories;
using CliniSys.Application.Tests.TestSupport;
using CliniSys.Domain.Entities;
using FluentAssertions;
using NSubstitute;

namespace CliniSys.Application.Tests.Patients;

[TestFixture]
public class PatientEmailHandlerTests
{
    [TestCase("", null)]
    [TestCase("   ", null)]
    [TestCase(null, null)]
    [TestCase("ana@example.com", "ana@example.com")]
    public async Task Create_StoresABlankEmailAsNull(string? email, string? expected)
    {
        Patient? added = null;
        var repo = Substitute.For<IPatientRepository>();
        await repo.AddAsync(Arg.Do<Patient>(p => added = p), Arg.Any<CancellationToken>());

        await new CreatePatientCommandHandler(repo).Handle(
            Builders.CreatePatientCommand(email: email), CancellationToken.None);

        added!.Email.Should().Be(expected);
    }

    [TestCase("", null)]
    [TestCase("   ", null)]
    [TestCase(null, null)]
    [TestCase("new@example.com", "new@example.com")]
    public async Task Update_StoresABlankEmailAsNull(string? email, string? expected)
    {
        var patient = Builders.Patient();
        patient.Email = "old@example.com";
        var repo = Substitute.For<IPatientRepository>();
        repo.GetByIdAsync(patient.Id, Arg.Any<CancellationToken>()).Returns(patient);

        await new UpdatePatientCommandHandler(repo).Handle(
            Builders.UpdatePatientCommand(patient.Id, email: email), CancellationToken.None);

        patient.Email.Should().Be(expected);
        await repo.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
