using CliniSys.Application.Common.Interfaces;

namespace CliniSys.Application.Commands.DoctorAvailability.CreateTimeOff;

/// <summary>Command to register time off for a doctor.</summary>
/// <param name="DoctorId">Doctor identifier.</param>
/// <param name="StartsAt">Start, in the clinic's wall-clock time.</param>
/// <param name="EndsAt">End (exclusive), in the clinic's wall-clock time.</param>
/// <param name="Reason">Optional reason.</param>
public record CreateTimeOffCommand(
    Guid DoctorId, DateTime StartsAt, DateTime EndsAt, string? Reason) : ICommand<Guid>;
