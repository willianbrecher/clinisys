using CliniSys.Application.Commands.Appointments.RescheduleAppointment;
using CliniSys.Application.Common.Interfaces;
using CliniSys.Application.Tests.TestSupport;
using FluentValidation.TestHelper;
using NSubstitute;

namespace CliniSys.Application.Tests.Appointments;

[TestFixture]
public class RescheduleAppointmentCommandValidatorTests
{
    private static readonly DateTime ClinicNow = new(2030, 1, 7, 10, 0, 0);

    private RescheduleAppointmentCommandValidator _validator = null!;

    [SetUp]
    public void SetUp()
    {
        var clock = Substitute.For<IClinicClock>();
        clock.GetLocalNowAsync(Arg.Any<CancellationToken>()).Returns(ClinicNow);
        _validator = new RescheduleAppointmentCommandValidator(clock);
    }

    [Test]
    public async Task Valid_command_passes()
    {
        var result = await _validator.TestValidateAsync(Builders.RescheduleAppointmentCommand());
        result.ShouldNotHaveAnyValidationErrors();
    }

    [TestCase(-1)]
    [TestCase(0)]
    public async Task StartsAt_not_after_clinic_time_fails(int minutes)
    {
        var result = await _validator.TestValidateAsync(
            Builders.RescheduleAppointmentCommand(startsAt: ClinicNow.AddMinutes(minutes)));
        result.ShouldHaveValidationErrorFor(x => x.StartsAt)
            .WithErrorMessage("StartsAt must be in the future.");
    }

    [Test]
    public async Task StartsAt_one_minute_after_clinic_time_passes()
    {
        var result = await _validator.TestValidateAsync(
            Builders.RescheduleAppointmentCommand(startsAt: ClinicNow.AddMinutes(1)));
        result.ShouldNotHaveValidationErrorFor(x => x.StartsAt);
    }

    [TestCase(4)]
    [TestCase(481)]
    public async Task DurationMinutes_outside_5_to_480_fails(int minutes)
    {
        var result = await _validator.TestValidateAsync(
            Builders.RescheduleAppointmentCommand(durationMinutes: minutes));
        result.ShouldHaveValidationErrorFor(x => x.DurationMinutes);
    }
}
