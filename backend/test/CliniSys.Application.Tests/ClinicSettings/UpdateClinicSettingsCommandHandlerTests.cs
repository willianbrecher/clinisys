using CliniSys.Application.Commands.ClinicSettings.UpdateClinicSettings;
using CliniSys.Application.Common.Interfaces;
using CliniSys.Application.Common.Interfaces.Repositories;
using CliniSys.Application.Tests.TestSupport;
using FluentAssertions;
using NSubstitute;

namespace CliniSys.Application.Tests.ClinicSettings;

[TestFixture]
public class UpdateClinicSettingsCommandHandlerTests
{
    [TestCase("Europe/Madrid", "Europe/Madrid")]
    [TestCase(null, "America/Manaus")]
    public async Task Handle_UpdatesTimeZoneOnlyWhenProvided(string? requested, string expected)
    {
        var settings = Builders.ClinicSettings();
        settings.TimeZoneId = "America/Manaus";
        var repo = Substitute.For<IClinicSettingsRepository>();
        repo.GetSingletonAsync(Arg.Any<CancellationToken>()).Returns(settings);
        var sut = new UpdateClinicSettingsCommandHandler(repo, Substitute.For<IEmailSender>());

        await sut.Handle(
            new UpdateClinicSettingsCommand("09:00", "17:00", "1,2", null, requested), CancellationToken.None);

        settings.TimeZoneId.Should().Be(expected);
        settings.OpenTime.Should().Be(new TimeOnly(9, 0));
        await repo.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
