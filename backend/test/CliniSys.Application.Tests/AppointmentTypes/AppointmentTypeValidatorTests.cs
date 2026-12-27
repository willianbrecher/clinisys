using CliniSys.Application.Commands.AppointmentTypes.CreateAppointmentType;
using CliniSys.Application.Commands.AppointmentTypes.UpdateAppointmentType;
using FluentAssertions;

namespace CliniSys.Application.Tests.AppointmentTypes;

[TestFixture]
public class AppointmentTypeValidatorTests
{
    private static readonly string LongestName = new('a', 100);

    private static IEnumerable<TestCaseData> Cases()
    {
        yield return new TestCaseData("First visit", 45, "#8b5cf6", true);
        yield return new TestCaseData(LongestName, 5, "#ABCDEF", true);
        yield return new TestCaseData("First visit", 480, "#000000", true);
        yield return new TestCaseData(LongestName + "a", 45, "#8b5cf6", false);
        yield return new TestCaseData("", 45, "#8b5cf6", false);
        yield return new TestCaseData("   ", 45, "#8b5cf6", false);
        yield return new TestCaseData(null, 45, "#8b5cf6", false);
        yield return new TestCaseData("First visit", 4, "#8b5cf6", false);
        yield return new TestCaseData("First visit", 481, "#8b5cf6", false);
        yield return new TestCaseData("First visit", 45, "8b5cf6", false);
        yield return new TestCaseData("First visit", 45, "#8b5cf", false);
        yield return new TestCaseData("First visit", 45, "#8b5cfg", false);
        yield return new TestCaseData("First visit", 45, "#8b5cf6\n", false);
        yield return new TestCaseData("First visit", 45, "", false);
        yield return new TestCaseData("First visit", 45, null, false);
    }

    [TestCaseSource(nameof(Cases))]
    public void Create_and_update_share_the_same_rules(string? name, int duration, string? color, bool valid)
    {
        new CreateAppointmentTypeCommandValidator()
            .Validate(new CreateAppointmentTypeCommand(name!, duration, color!)).IsValid.Should().Be(valid);
        new UpdateAppointmentTypeCommandValidator()
            .Validate(new UpdateAppointmentTypeCommand(Guid.NewGuid(), name!, duration, color!, true))
            .IsValid.Should().Be(valid);
    }
}
