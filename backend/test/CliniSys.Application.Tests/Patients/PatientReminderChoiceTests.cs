using CliniSys.Application.Commands.Patients.CreatePatient;
using CliniSys.Application.Commands.Patients.UpdatePatient;
using CliniSys.Application.Common.Interfaces.Repositories;
using CliniSys.Application.Tests.TestSupport;
using CliniSys.Domain.Entities;
using FluentAssertions;
using NSubstitute;

namespace CliniSys.Application.Tests.Patients;

[TestFixture]
public class PatientReminderChoiceTests
{
    [TestCase(null, true)]
    [TestCase(true, true)]
    [TestCase(false, false)]
    public async Task Create_ReceivesRemindersUnlessDeclined(bool? requested, bool expected)
    {
        Patient? added = null;
        var repo = Substitute.For<IPatientRepository>();
        await repo.AddAsync(Arg.Do<Patient>(p => added = p), Arg.Any<CancellationToken>());

        await new CreatePatientCommandHandler(repo).Handle(
            Builders.CreatePatientCommand(receivesReminders: requested), CancellationToken.None);

        added!.ReceivesReminders.Should().Be(expected);
    }

    [TestCase(false, null, false)]
    [TestCase(true, null, true)]
    [TestCase(false, true, true)]
    [TestCase(true, false, false)]
    public async Task Update_KeepsTheChoiceWhenOmitted(bool current, bool? requested, bool expected)
    {
        var patient = Builders.Patient();
        patient.ReceivesReminders = current;
        var repo = Substitute.For<IPatientRepository>();
        repo.GetByIdAsync(patient.Id, Arg.Any<CancellationToken>()).Returns(patient);

        await new UpdatePatientCommandHandler(repo).Handle(
            Builders.UpdatePatientCommand(patient.Id, receivesReminders: requested), CancellationToken.None);

        patient.ReceivesReminders.Should().Be(expected);
    }
}
