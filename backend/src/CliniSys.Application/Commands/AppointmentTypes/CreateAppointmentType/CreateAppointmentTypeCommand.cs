using CliniSys.Application.Common.Interfaces;

namespace CliniSys.Application.Commands.AppointmentTypes.CreateAppointmentType;

/// <summary>Command to create an appointment type.</summary>
/// <param name="Name">Unique name, ignoring case and outer spaces.</param>
/// <param name="DefaultDurationMinutes">Duration suggested when booking, in minutes.</param>
/// <param name="Color">Color in #RRGGBB format.</param>
public record CreateAppointmentTypeCommand(
    string Name, int DefaultDurationMinutes, string Color) : ICommand<Guid>;
