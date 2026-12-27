using System.Globalization;

namespace CliniSys.Application.Common.Scheduling;

internal static class WallClockFormat
{
    // Without an offset, so browsers don't shift the clinic's wall-clock time.
    public static string ToWallClockString(this DateTime value) =>
        value.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture);
}
