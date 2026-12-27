using CliniSys.Application.Common.Interfaces;

namespace CliniSys.Application.Queries.AppointmentTypes.GetAppointmentTypes;

/// <summary>Query for the clinic's appointment types.</summary>
/// <param name="IncludeInactive">Whether to include inactive types.</param>
public record GetAppointmentTypesQuery(bool IncludeInactive = false) : IQuery<IReadOnlyList<AppointmentTypeModel>>;
