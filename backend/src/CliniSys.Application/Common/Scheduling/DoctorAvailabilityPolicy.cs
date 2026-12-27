using CliniSys.Application.Common.Exceptions;
using CliniSys.Domain.Entities;

namespace CliniSys.Application.Common.Scheduling;

/// <summary>Decides whether a doctor can take an appointment at a given time.</summary>
public static class DoctorAvailabilityPolicy
{
    /// <summary>Throws <see cref="ConflictException"/> when the doctor is unavailable.</summary>
    /// <param name="startsAt">Appointment start.</param>
    /// <param name="durationMinutes">Appointment duration in minutes.</param>
    /// <param name="periods">The doctor's working periods. Empty means no schedule is configured.</param>
    /// <param name="timeOff">The doctor's time off around the appointment.</param>
    public static void EnsureAvailable(
        DateTime startsAt, int durationMinutes,
        IReadOnlyCollection<DoctorWorkingPeriod> periods,
        IReadOnlyCollection<DoctorTimeOff> timeOff)
    {
        var endsAt = startsAt.AddMinutes(durationMinutes);

        var works = periods.Count == 0 || periods.Any(p =>
            p.DayOfWeek == startsAt.DayOfWeek
            && startsAt >= startsAt.Date.Add(p.StartTime.ToTimeSpan())
            && endsAt <= startsAt.Date.Add(p.EndTime.ToTimeSpan()));
        if (!works)
            throw new ConflictException("The doctor does not work at that time.");

        if (timeOff.Any(t => startsAt < t.EndsAt && endsAt > t.StartsAt))
            throw new ConflictException("The doctor is on time off at that time.");
    }
}
