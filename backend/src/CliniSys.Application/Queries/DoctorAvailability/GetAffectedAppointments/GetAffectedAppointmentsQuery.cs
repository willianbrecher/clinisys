using CliniSys.Application.Common.Interfaces;

namespace CliniSys.Application.Queries.DoctorAvailability.GetAffectedAppointments;

/// <summary>Query for the active appointments that time off in a range would overlap.</summary>
/// <param name="DoctorId">Doctor identifier.</param>
/// <param name="StartsAt">Range start.</param>
/// <param name="EndsAt">Range end (exclusive).</param>
public record GetAffectedAppointmentsQuery(
    Guid DoctorId, DateTime StartsAt, DateTime EndsAt) : IQuery<IReadOnlyList<AffectedAppointmentModel>>;
