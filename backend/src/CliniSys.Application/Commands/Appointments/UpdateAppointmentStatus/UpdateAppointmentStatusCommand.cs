using CliniSys.Application.Common.Interfaces;
using CliniSys.Domain.Enums;
using MediatR;

namespace CliniSys.Application.Commands.Appointments.UpdateAppointmentStatus;

/// <summary>Command to transition an appointment to a new status.</summary>
/// <param name="Id">Appointment identifier.</param>
/// <param name="Status">Target status.</param>
/// <param name="ActingDoctorId">The user's doctor ID, or <see langword="null"/> for Admin and Staff.</param>
public record UpdateAppointmentStatusCommand(
    Guid Id, AppointmentStatus Status, Guid? ActingDoctorId) : ICommand<Unit>;
