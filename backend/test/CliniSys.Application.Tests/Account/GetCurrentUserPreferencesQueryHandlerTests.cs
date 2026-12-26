using CliniSys.Application.Common.Interfaces.Repositories;
using CliniSys.Application.Queries.Account.GetCurrentUserPreferences;
using CliniSys.Application.Tests.TestSupport;
using CliniSys.Domain.Enums;
using FluentAssertions;
using NSubstitute;
using NSubstitute.ReturnsExtensions;

namespace CliniSys.Application.Tests.Account;

[TestFixture]
public class GetCurrentUserPreferencesQueryHandlerTests
{
    private IUserRepository _users = null!;
    private GetCurrentUserPreferencesQueryHandler _sut = null!;

    [SetUp]
    public void SetUp()
    {
        _users = Substitute.For<IUserRepository>();
        _sut = new GetCurrentUserPreferencesQueryHandler(_users);
    }

    [Test]
    public async Task Handle_WhenUserExists_ReturnsStoredPreferences()
    {
        var user = Builders.User(theme: ThemePreference.Dark, language: "es-ES");
        _users.GetByIdAsync(user.Id, Arg.Any<CancellationToken>()).Returns(user);

        var result = await _sut.Handle(new GetCurrentUserPreferencesQuery(user.Id), CancellationToken.None);

        result.Should().Be(new CurrentUserPreferencesModel(ThemePreference.Dark, "es-ES"));
    }

    [Test]
    public async Task Handle_WhenUserIsGone_ReturnsNull()
    {
        _users.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).ReturnsNull();

        var result = await _sut.Handle(
            new GetCurrentUserPreferencesQuery(Guid.NewGuid()), CancellationToken.None);

        result.Should().BeNull();
    }
}
