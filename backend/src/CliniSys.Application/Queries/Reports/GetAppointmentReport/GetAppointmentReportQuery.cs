using CliniSys.Application.Common.Interfaces;

namespace CliniSys.Application.Queries.Reports.GetAppointmentReport;

/// <summary>Summarizes the appointments of a period.</summary>
/// <param name="From">First date of the period.</param>
/// <param name="To">Last date of the period, included. Yesterday at the latest.</param>
/// <param name="DoctorId">Optional doctor filter.</param>
public record GetAppointmentReportQuery(DateOnly? From, DateOnly? To, Guid? DoctorId)
    : IQuery<AppointmentReportModel>;
