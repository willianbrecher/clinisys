namespace CliniSys.Api.Requests.Appointments;

/// <summary>HTTP body for PUT /api/appointments/{id}.</summary>
/// <param name="StartsAt">New UTC start time.</param>
/// <param name="DurationMinutes">New duration in minutes.</param>
/// <param name="Notes">New notes. Null leaves them unchanged; an empty string clears them.</param>
/// <param name="AppointmentTypeId">New appointment type. Unlike the notes, null removes it.</param>
public record RescheduleAppointmentRequest(
    DateTime StartsAt, int DurationMinutes, string? Notes = null, Guid? AppointmentTypeId = null);
