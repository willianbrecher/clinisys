using CliniSys.Application.Common.Exceptions;
using CliniSys.Domain.Entities;
using CliniSys.Domain.Enums;
using static CliniSys.Domain.Enums.AppointmentStatus;

namespace CliniSys.Application.Common.Scheduling;

/// <summary>Decides which status changes an appointment accepts and who can make them.</summary>
public static class AppointmentStatusPolicy
{
    /// <summary>Whether an appointment can go from one status to another.</summary>
    /// <param name="from">Current status.</param>
    /// <param name="to">Target status.</param>
    public static bool CanChange(AppointmentStatus from, AppointmentStatus to) => from switch
    {
        Scheduled  => to is Confirmed or Arrived or InProgress or Completed or Cancelled or NoShow,
        Confirmed  => to is Arrived or InProgress or Completed or Cancelled or NoShow,
        Arrived    => to is InProgress or Completed or Cancelled,
        InProgress => to is Completed,
        _          => false
    };

    /// <summary>Throws unless the user can make the change. Doctors only start and finish their own visits.</summary>
    /// <param name="appointment">Appointment to change.</param>
    /// <param name="actingDoctorId">The user's doctor ID, or <see langword="null"/> for Admin and Staff.</param>
    /// <param name="allowedForDoctors">Whether doctors can make this change on their own appointments.</param>
    public static void EnsureCanAct(Appointment appointment, Guid? actingDoctorId, bool allowedForDoctors)
    {
        if (actingDoctorId is null) return;
        if (appointment.DoctorId != actingDoctorId)
            throw new ForbiddenException("Doctors can only change their own appointments.");
        if (!allowedForDoctors)
            throw new ForbiddenException("Doctors can only start and finish visits.");
    }
}
