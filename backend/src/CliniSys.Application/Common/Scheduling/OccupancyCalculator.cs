using CliniSys.Domain.Entities;

namespace CliniSys.Application.Common.Scheduling;

/// <summary>A stretch of clinic wall-clock time.</summary>
/// <param name="Start">Start, included.</param>
/// <param name="End">End, not included.</param>
public readonly record struct TimeSlot(DateTime Start, DateTime End);

/// <summary>When the clinic is open.</summary>
/// <param name="Days">Open weekdays.</param>
/// <param name="OpenTime">Opening time.</param>
/// <param name="CloseTime">Closing time.</param>
public record OpeningHours(IReadOnlySet<DayOfWeek> Days, TimeOnly OpenTime, TimeOnly CloseTime);

/// <summary>Calculates how much of a doctor's available time was booked.</summary>
public static class OccupancyCalculator
{
    /// <summary>Returns the times a doctor could be booked on a range of dates.</summary>
    /// <param name="from">First date.</param>
    /// <param name="to">Last date, included.</param>
    /// <param name="opening">The clinic's opening hours.</param>
    /// <param name="periods">The doctor's working periods. Empty means the opening hours apply.</param>
    /// <param name="timeOff">The doctor's time off, which may overlap.</param>
    public static List<TimeSlot> GetAvailable(
        DateOnly from, DateOnly to, OpeningHours opening,
        IReadOnlyCollection<DoctorWorkingPeriod> periods, IReadOnlyCollection<DoctorTimeOff> timeOff)
    {
        var slots = new List<TimeSlot>();
        for (var date = from; date <= to; date = date.AddDays(1))
        {
            if (!opening.Days.Contains(date.DayOfWeek)) continue;

            var hours = periods.Count == 0
                ? [(opening.OpenTime, opening.CloseTime)]
                : periods.Where(p => p.DayOfWeek == date.DayOfWeek).Select(p => (p.StartTime, p.EndTime));
            foreach (var (startTime, endTime) in hours)
            {
                var start = startTime > opening.OpenTime ? startTime : opening.OpenTime;
                var end = endTime < opening.CloseTime ? endTime : opening.CloseTime;
                if (start < end) slots.Add(new TimeSlot(date.ToDateTime(start), date.ToDateTime(end)));
            }
        }
        return timeOff.Aggregate(slots, (left, off) => left.SelectMany(s => Remove(s, off)).ToList());
    }

    /// <summary>Returns the total length of the slots in minutes, counting overlapping time once.</summary>
    /// <param name="slots">Slots in any order.</param>
    public static int CountMinutes(IEnumerable<TimeSlot> slots)
    {
        var total = TimeSpan.Zero;
        var countedUntil = DateTime.MinValue;
        foreach (var slot in slots.OrderBy(s => s.Start))
        {
            var start = slot.Start > countedUntil ? slot.Start : countedUntil;
            if (slot.End <= start) continue;
            total += slot.End - start;
            countedUntil = slot.End;
        }
        return (int)total.TotalMinutes;
    }

    private static IEnumerable<TimeSlot> Remove(TimeSlot slot, DoctorTimeOff off)
    {
        if (off.EndsAt <= slot.Start || off.StartsAt >= slot.End)
        {
            yield return slot;
            yield break;
        }
        if (off.StartsAt > slot.Start) yield return slot with { End = off.StartsAt };
        if (off.EndsAt < slot.End) yield return slot with { Start = off.EndsAt };
    }
}
