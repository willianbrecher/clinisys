using CliniSys.Application.Common.Interfaces;
using CliniSys.Domain.Enums;
using MediatR;

namespace CliniSys.Application.Commands.Appointments.UndoAppointmentStatus;

/// <summary>Command to undo a check-in or the start of a visit.</summary>
/// <param name="Id">Appointment identifier.</param>
/// <param name="Status">The status being undone, so that repeating the request doesn't go back two steps.</param>
/// <param name="ActingDoctorId">The user's doctor ID, or <see langword="null"/> for Admin and Staff.</param>
public record UndoAppointmentStatusCommand(
    Guid Id, AppointmentStatus Status, Guid? ActingDoctorId) : ICommand<Unit>;
