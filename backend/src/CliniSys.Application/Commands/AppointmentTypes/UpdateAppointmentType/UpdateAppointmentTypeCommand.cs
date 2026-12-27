using CliniSys.Application.Common.Interfaces;
using MediatR;

namespace CliniSys.Application.Commands.AppointmentTypes.UpdateAppointmentType;

/// <summary>Command to update an appointment type.</summary>
/// <param name="Id">Appointment type identifier.</param>
/// <param name="Name">Unique name, ignoring case and outer spaces.</param>
/// <param name="DefaultDurationMinutes">Duration suggested when booking, in minutes.</param>
/// <param name="Color">Color in #RRGGBB format.</param>
/// <param name="IsActive">Whether it can be assigned to appointments.</param>
public record UpdateAppointmentTypeCommand(
    Guid Id, string Name, int DefaultDurationMinutes, string Color, bool IsActive) : ICommand<Unit>;
