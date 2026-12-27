using CliniSys.Application.Common.Interfaces;

namespace CliniSys.Application.Queries.DoctorAvailability.GetDoctorAvailability;

/// <summary>Query for a doctor's weekly schedule and the time off overlapping a range.</summary>
/// <param name="DoctorId">Doctor identifier.</param>
/// <param name="From">Range start.</param>
/// <param name="To">Range end (exclusive).</param>
public record GetDoctorAvailabilityQuery(Guid DoctorId, DateTime From, DateTime To) : IQuery<DoctorAvailabilityModel>;
