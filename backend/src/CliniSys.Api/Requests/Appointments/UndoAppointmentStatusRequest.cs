using CliniSys.Domain.Enums;

namespace CliniSys.Api.Requests.Appointments;

/// <summary>HTTP body for POST /api/appointments/{id}/undo-status.</summary>
/// <param name="Status">The status being undone.</param>
public record UndoAppointmentStatusRequest(AppointmentStatus Status);
