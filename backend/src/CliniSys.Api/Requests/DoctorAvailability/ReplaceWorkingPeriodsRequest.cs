using CliniSys.Application.Common.Models;

namespace CliniSys.Api.Requests.DoctorAvailability;

/// <summary>HTTP body for PUT /api/doctors/{doctorId}/availability/working-periods.</summary>
/// <param name="Periods">The whole week. Empty to follow the clinic hours.</param>
public record ReplaceWorkingPeriodsRequest(List<WorkingPeriodModel> Periods);
