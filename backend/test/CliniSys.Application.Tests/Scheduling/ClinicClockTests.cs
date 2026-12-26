using CliniSys.Application.Common.Interfaces.Repositories;
using CliniSys.Application.Common.Scheduling;
using CliniSys.Application.Tests.TestSupport;
using FluentAssertions;
using NSubstitute;

namespace CliniSys.Application.Tests.Scheduling;

[TestFixture]
public class ClinicClockTests
{
    [TestCase("America/Sao_Paulo", "2030-01-07T15:00:00Z", "2030-01-07T12:00:00")]
    [TestCase("UTC", "2030-01-07T15:00:00Z", "2030-01-07T15:00:00")]
    [TestCase("Asia/Tokyo", "2030-01-07T15:00:00Z", "2030-01-08T00:00:00")]
    [TestCase("America/Sao_Paulo", "2030-01-08T01:00:00Z", "2030-01-07T22:00:00")]
    [TestCase("America/New_York", "2026-03-08T06:59:00Z", "2026-03-08T01:59:00")]
    [TestCase("America/New_York", "2026-03-08T07:00:00Z", "2026-03-08T03:00:00")]
    public async Task GetLocalNowAsync_ReturnsTimeInClinicZone(string zone, string utcNow, string expected)
    {
        var settings = Builders.ClinicSettings();
        settings.TimeZoneId = zone;
        var repo = Substitute.For<IClinicSettingsRepository>();
        repo.GetSingletonAsync(Arg.Any<CancellationToken>()).Returns(settings);
        var sut = new ClinicClock(repo, new FixedTimeProvider(DateTimeOffset.Parse(utcNow)));

        var now = await sut.GetLocalNowAsync();

        now.Should().Be(DateTime.Parse(expected));
        now.Kind.Should().Be(DateTimeKind.Unspecified);
    }

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}
