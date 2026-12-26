using CliniSys.Application.Commands.Appointments.CreateAppointment;
using CliniSys.Application.Common.Interfaces;
using CliniSys.Application.Tests.TestSupport;
using FluentValidation.TestHelper;
using NSubstitute;

namespace CliniSys.Application.Tests.Appointments;

[TestFixture]
public class CreateAppointmentCommandValidatorTests
{
    private static readonly DateTime ClinicNow = new(2030, 1, 7, 10, 0, 0);

    private CreateAppointmentCommandValidator _validator = null!;

    [SetUp]
    public void SetUp()
    {
        var clock = Substitute.For<IClinicClock>();
        clock.GetLocalNowAsync(Arg.Any<CancellationToken>()).Returns(ClinicNow);
        _validator = new CreateAppointmentCommandValidator(clock);
    }

    [Test]
    public async Task Valid_command_passes()
    {
        var result = await _validator.TestValidateAsync(Builders.CreateAppointmentCommand());
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Test]
    public async Task Empty_PatientId_fails()
    {
        var result = await _validator.TestValidateAsync(Builders.CreateAppointmentCommand(patientId: Guid.Empty));
        result.ShouldHaveValidationErrorFor(x => x.PatientId);
    }

    [Test]
    public async Task Empty_DoctorId_fails()
    {
        var result = await _validator.TestValidateAsync(Builders.CreateAppointmentCommand(doctorId: Guid.Empty));
        result.ShouldHaveValidationErrorFor(x => x.DoctorId);
    }

    [TestCase(-1)]
    [TestCase(0)]
    public async Task StartsAt_not_after_clinic_time_fails(int minutes)
    {
        var result = await _validator.TestValidateAsync(
            Builders.CreateAppointmentCommand(startsAt: ClinicNow.AddMinutes(minutes)));
        result.ShouldHaveValidationErrorFor(x => x.StartsAt)
            .WithErrorMessage("StartsAt must be in the future.");
    }

    [Test]
    public async Task StartsAt_one_minute_after_clinic_time_passes()
    {
        var result = await _validator.TestValidateAsync(
            Builders.CreateAppointmentCommand(startsAt: ClinicNow.AddMinutes(1)));
        result.ShouldNotHaveValidationErrorFor(x => x.StartsAt);
    }

    [TestCase(4)]
    [TestCase(481)]
    public async Task DurationMinutes_outside_5_to_480_fails(int minutes)
    {
        var result = await _validator.TestValidateAsync(Builders.CreateAppointmentCommand(durationMinutes: minutes));
        result.ShouldHaveValidationErrorFor(x => x.DurationMinutes);
    }

    [TestCase(5)]
    [TestCase(60)]
    [TestCase(480)]
    public async Task DurationMinutes_within_5_to_480_passes(int minutes)
    {
        var result = await _validator.TestValidateAsync(Builders.CreateAppointmentCommand(durationMinutes: minutes));
        result.ShouldNotHaveValidationErrorFor(x => x.DurationMinutes);
    }
}
