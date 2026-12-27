using CliniSys.Application.Common.Interfaces;
using MediatR;

namespace CliniSys.Application.Commands.DoctorAvailability.DeleteTimeOff;

/// <summary>Command to delete a doctor's time off.</summary>
/// <param name="DoctorId">Doctor identifier.</param>
/// <param name="Id">Time-off identifier.</param>
public record DeleteTimeOffCommand(Guid DoctorId, Guid Id) : ICommand<Unit>;
