namespace CliniSys.Application.Common.Scheduling;

internal static class DateRangeRules
{
    public const string Message = "The range must start before it ends and cover at most 366 days.";

    public static bool IsValid(DateTime from, DateTime to) =>
        from != default && from < to && to - from <= TimeSpan.FromDays(366);
}
