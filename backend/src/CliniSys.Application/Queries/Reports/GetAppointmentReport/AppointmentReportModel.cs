using CliniSys.Application.Queries.Appointments.GetAppointments;

namespace CliniSys.Application.Queries.Reports.GetAppointmentReport;

/// <summary>Summary of the appointments of a period.</summary>
/// <param name="From">First date of the period.</param>
/// <param name="To">Last date of the period, included.</param>
/// <param name="Totals">Figures of every doctor together.</param>
/// <param name="Doctors">Figures of each doctor, by name.</param>
/// <param name="Unresolved">The oldest appointments without an outcome. <see cref="Totals"/> has the full count.</param>
public record AppointmentReportModel(
    DateOnly From, DateOnly To, ReportFiguresModel Totals,
    IReadOnlyList<DoctorReportModel> Doctors, IReadOnlyList<AppointmentModel> Unresolved);

/// <summary>Figures of one doctor.</summary>
/// <param name="DoctorId">Doctor identifier.</param>
/// <param name="DoctorName">Doctor's name.</param>
/// <param name="Figures">The doctor's figures.</param>
public record DoctorReportModel(Guid DoctorId, string DoctorName, ReportFiguresModel Figures);

/// <summary>Appointment counts, minutes and the rates calculated from them.</summary>
/// <param name="Completed">Completed appointments.</param>
/// <param name="NoShow">Missed appointments.</param>
/// <param name="Cancelled">Cancelled appointments.</param>
/// <param name="Unresolved">Appointments without an outcome.</param>
/// <param name="BookedMinutes">Time taken by appointments that weren't cancelled.</param>
/// <param name="AvailableMinutes">Time that could be booked, plus any time booked outside it.</param>
public record ReportFiguresModel(
    int Completed, int NoShow, int Cancelled, int Unresolved, int BookedMinutes, int AvailableMinutes)
{
    /// <summary>Missed out of completed and missed, from 0 to 1. <see langword="null"/> without any.</summary>
    public double? NoShowRate => Divide(NoShow, Completed + NoShow);

    /// <summary>Cancelled out of all with an outcome, from 0 to 1. <see langword="null"/> without any.</summary>
    public double? CancellationRate => Divide(Cancelled, Completed + NoShow + Cancelled);

    /// <summary>Booked out of available time, from 0 to 1. <see langword="null"/> without available time.</summary>
    public double? Occupancy => Divide(BookedMinutes, AvailableMinutes);

    private static double? Divide(int part, int whole) => whole == 0 ? null : (double)part / whole;
}
