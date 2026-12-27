namespace CliniSys.Application.Common.Models;

/// <summary>A weekly working period, as read and written through the API.</summary>
/// <param name="DayOfWeek">Weekday number (0=Sun…6=Sat).</param>
/// <param name="StartTime">Start time in HH:mm.</param>
/// <param name="EndTime">End time in HH:mm.</param>
public record WorkingPeriodModel(int DayOfWeek, string StartTime, string EndTime);
