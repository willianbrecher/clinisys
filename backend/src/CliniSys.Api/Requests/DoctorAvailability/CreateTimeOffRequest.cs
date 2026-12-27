namespace CliniSys.Api.Requests.DoctorAvailability;

/// <summary>HTTP body for POST /api/doctors/{doctorId}/availability/time-off.</summary>
/// <param name="StartsAt">Start, in the clinic's wall-clock time.</param>
/// <param name="EndsAt">End (exclusive), in the clinic's wall-clock time.</param>
/// <param name="Reason">Optional reason.</param>
public record CreateTimeOffRequest(DateTime StartsAt, DateTime EndsAt, string? Reason);
