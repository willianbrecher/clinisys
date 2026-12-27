using CliniSys.Application.Commands.ClinicSettings.UpdateClinicSettings;
using CliniSys.Application.Common.Exceptions;
using CliniSys.Application.Common.Interfaces;
using CliniSys.Application.Common.Interfaces.Repositories;
using CliniSys.Application.Tests.TestSupport;
using FluentAssertions;
using FluentValidation.TestHelper;
using NSubstitute;

namespace CliniSys.Application.Tests.ClinicSettings;

[TestFixture]
public class ReminderSettingsTests
{
    private static readonly UpdateClinicSettingsCommand Command = new("08:00", "18:00", "1,2,3,4,5", null);

    private Domain.Entities.ClinicSettings _settings = null!;
    private IClinicSettingsRepository _repo = null!;
    private IEmailSender _email = null!;

    [SetUp]
    public void SetUp()
    {
        _settings = Builders.ClinicSettings();
        _settings.Name = "Clínica Exemplo";
        _settings.Address = "Rua das Flores, 100";
        _settings.Phone = "(11) 5555-0100";
        _repo = Substitute.For<IClinicSettingsRepository>();
        _repo.GetSingletonAsync(Arg.Any<CancellationToken>()).Returns(_settings);
        _email = Substitute.For<IEmailSender>();
        _email.IsConfigured.Returns(true);
    }

    [Test]
    public async Task Handle_SavesTrimmedValues()
    {
        await Handle(Command with
        {
            Name = " Nova Clínica ", Address = " Rua B ", Phone = " 1 ",
            RemindersEnabled = true, ReminderHoursBefore = 48, ReminderLanguage = "es-ES"
        });

        _settings.Should().BeEquivalentTo(new
        {
            Name = "Nova Clínica", Address = "Rua B", Phone = "1",
            RemindersEnabled = true, ReminderHoursBefore = 48, ReminderLanguage = "es-ES"
        });
        await _repo.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task Handle_KeepsOmittedValues()
    {
        _settings.RemindersEnabled = true;
        _settings.ReminderHoursBefore = 48;
        _settings.ReminderLanguage = "es-ES";

        await Handle(Command);

        _settings.Should().BeEquivalentTo(new
        {
            Name = "Clínica Exemplo", Address = "Rua das Flores, 100", Phone = "(11) 5555-0100",
            RemindersEnabled = true, ReminderHoursBefore = 48, ReminderLanguage = "es-ES"
        });
    }

    [Test]
    public async Task Handle_WithRemindersOff_ClearsDetails()
    {
        await Handle(Command with { Name = "", Address = " ", Phone = "" });

        _settings.Should().BeEquivalentTo(new { Name = "", Address = "", Phone = "" });
    }

    [TestCase(false, true)]
    [TestCase(true, null)]
    public async Task Handle_WithRemindersOnAndNoName_ThrowsConflictWithoutSaving(bool wasOn, bool? requested)
    {
        _settings.RemindersEnabled = wasOn;

        await ShouldConflict(Command with { Name = " ", RemindersEnabled = requested }, "*clinic name*");
    }

    [Test]
    public async Task Handle_TurningRemindersOnWithoutMailServer_ThrowsConflictWithoutSaving()
    {
        _email.IsConfigured.Returns(false);

        await ShouldConflict(Command with { RemindersEnabled = true }, "*mail server*");
    }

    [TestCase(true)]
    [TestCase(null)]
    public async Task Handle_WithRemindersAlreadyOn_DoesNotRequireMailServer(bool? requested)
    {
        _settings.RemindersEnabled = true;
        _email.IsConfigured.Returns(false);

        await Handle(Command with { RemindersEnabled = requested });

        await _repo.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    private static IEnumerable<TestCaseData> Cases()
    {
        yield return new TestCaseData(Command, true);
        yield return new TestCaseData(Command with { Name = "", Address = "", Phone = "" }, true);
        yield return new TestCaseData(Command with { Name = new string('a', 200) }, true);
        yield return new TestCaseData(Command with { Name = new string('a', 201) }, false);
        yield return new TestCaseData(Command with { Address = new string('a', 301) }, false);
        yield return new TestCaseData(Command with { Phone = new string('1', 31) }, false);
        yield return new TestCaseData(Command with { Name = "Clinic\r\nBcc: x@example.com" }, false);
        yield return new TestCaseData(Command with { Address = "Line 1\nLine 2" }, false);
        yield return new TestCaseData(Command with { ReminderHoursBefore = 1 }, true);
        yield return new TestCaseData(Command with { ReminderHoursBefore = 168 }, true);
        yield return new TestCaseData(Command with { ReminderHoursBefore = 0 }, false);
        yield return new TestCaseData(Command with { ReminderHoursBefore = 169 }, false);
        yield return new TestCaseData(Command with { ReminderLanguage = "es-ES" }, true);
        yield return new TestCaseData(Command with { ReminderLanguage = "fr-FR" }, false);
        yield return new TestCaseData(Command with { ReminderLanguage = "" }, false);
    }

    [TestCaseSource(nameof(Cases))]
    public void Validator_ChecksTheNewFields(UpdateClinicSettingsCommand command, bool valid) =>
        new UpdateClinicSettingsCommandValidator().TestValidate(command).IsValid.Should().Be(valid);

    private Task Handle(UpdateClinicSettingsCommand command) =>
        new UpdateClinicSettingsCommandHandler(_repo, _email).Handle(command, CancellationToken.None);

    private async Task ShouldConflict(UpdateClinicSettingsCommand command, string message)
    {
        var act = () => Handle(command);

        await act.Should().ThrowAsync<ConflictException>().WithMessage(message);
        await _repo.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
