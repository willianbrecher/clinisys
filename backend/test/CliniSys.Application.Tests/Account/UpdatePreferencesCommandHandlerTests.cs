using CliniSys.Application.Commands.Account.UpdatePreferences;
using CliniSys.Application.Common.Exceptions;
using CliniSys.Application.Common.Interfaces.Repositories;
using CliniSys.Application.Tests.TestSupport;
using CliniSys.Domain.Enums;
using FluentAssertions;
using NSubstitute;
using NSubstitute.ReturnsExtensions;

namespace CliniSys.Application.Tests.Account;

[TestFixture]
public class UpdatePreferencesCommandHandlerTests
{
    private IUserRepository _repo = null!;
    private UpdatePreferencesCommandHandler _sut = null!;

    [SetUp]
    public void SetUp()
    {
        _repo = Substitute.For<IUserRepository>();
        _sut = new UpdatePreferencesCommandHandler(_repo);
    }

    [Test]
    public async Task Handle_WhenFound_UpdatesAndSaves()
    {
        var entity = Builders.User();
        _repo.GetByIdAsync(entity.Id, Arg.Any<CancellationToken>()).Returns(entity);

        await _sut.Handle(new UpdatePreferencesCommand(entity.Id, ThemePreference.Dark, "pt-BR"), CancellationToken.None);

        entity.ThemePreference.Should().Be(ThemePreference.Dark);
        entity.LanguagePreference.Should().Be("pt-BR");
        _repo.Received(1).Update(entity);
        await _repo.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task Handle_WhenMissing_ThrowsNotFoundWithoutSaving()
    {
        _repo.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).ReturnsNull();

        var act = () => _sut.Handle(new UpdatePreferencesCommand(Guid.NewGuid(), ThemePreference.Dark, "pt-BR"), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
        await _repo.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
