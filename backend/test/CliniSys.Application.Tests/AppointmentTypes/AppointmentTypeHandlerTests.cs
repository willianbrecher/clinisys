using CliniSys.Application.Commands.AppointmentTypes.CreateAppointmentType;
using CliniSys.Application.Commands.AppointmentTypes.UpdateAppointmentType;
using CliniSys.Application.Common.Exceptions;
using CliniSys.Application.Common.Interfaces.Repositories;
using CliniSys.Application.Queries.AppointmentTypes.GetAppointmentTypes;
using CliniSys.Application.Tests.TestSupport;
using CliniSys.Domain.Entities;
using FluentAssertions;
using NSubstitute;

namespace CliniSys.Application.Tests.AppointmentTypes;

[TestFixture]
public class AppointmentTypeHandlerTests
{
    private AppointmentType _type = null!;
    private IAppointmentTypeRepository _types = null!;

    [SetUp]
    public void SetUp()
    {
        _type = Builders.AppointmentType();
        _types = Substitute.For<IAppointmentTypeRepository>();
        _types.GetByIdAsync(_type.Id, Arg.Any<CancellationToken>()).Returns(_type);
    }

    [Test]
    public async Task Create_SavesAnActiveTypeWithATrimmedName()
    {
        AppointmentType? added = null;
        await _types.AddAsync(Arg.Do<AppointmentType>(t => added = t), Arg.Any<CancellationToken>());

        var id = await Create("  Follow-up ");

        added.Should().BeEquivalentTo(Builders.AppointmentType(id, "Follow-up", 20, "#ec4899"));
        await _types.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task Create_WithTakenName_ThrowsConflictWithoutSaving()
    {
        _types.NameExistsAsync("Follow-up", null, Arg.Any<CancellationToken>()).Returns(true);

        var act = () => Create(" Follow-up ");

        await act.Should().ThrowAsync<ConflictException>();
        await _types.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task Update_ReplacesTheDetails(bool isActive)
    {
        _type.IsActive = !isActive;

        await Update(_type.Id, " Follow-up ", isActive);

        _type.Should().BeEquivalentTo(Builders.AppointmentType(_type.Id, "Follow-up", 20, "#ec4899", isActive));
        _types.Received(1).Update(_type);
        await _types.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task Update_WithNameTakenByAnotherType_ThrowsConflictWithoutSaving()
    {
        _types.NameExistsAsync("Follow-up", _type.Id, Arg.Any<CancellationToken>()).Returns(true);

        var act = () => Update(_type.Id, " Follow-up ");

        await act.Should().ThrowAsync<ConflictException>();
        _type.Name.Should().Be("First visit");
        await _types.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task Update_OfUnknownType_ThrowsNotFound()
    {
        var act = () => Update(Guid.NewGuid(), "Follow-up");

        await act.Should().ThrowAsync<NotFoundException>();
        await _types.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task GetAll_ReturnsTheTypes(bool includeInactive)
    {
        _types.GetAllAsync(includeInactive, Arg.Any<CancellationToken>()).Returns([_type]);

        var result = await new GetAppointmentTypesQueryHandler(_types).Handle(
            new GetAppointmentTypesQuery(includeInactive), CancellationToken.None);

        result.Should().Equal(new AppointmentTypeModel(_type.Id, "First visit", 45, "#8b5cf6", true));
    }

    private Task<Guid> Create(string name) =>
        new CreateAppointmentTypeCommandHandler(_types).Handle(
            new CreateAppointmentTypeCommand(name, 20, "#ec4899"), CancellationToken.None);

    private Task Update(Guid id, string name, bool isActive = true) =>
        new UpdateAppointmentTypeCommandHandler(_types).Handle(
            new UpdateAppointmentTypeCommand(id, name, 20, "#ec4899", isActive), CancellationToken.None);
}
