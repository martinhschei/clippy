using System.Globalization;

namespace Clippy.Transformations;

public static class TimestampTransformer
{
    public static string ToUtcIso8601(DateTimeOffset timestamp) =>
        timestamp.UtcDateTime.ToString("O", CultureInfo.InvariantCulture);

    public static string ToLocalTime(DateTimeOffset timestamp) =>
        timestamp.ToLocalTime().ToString(
            "yyyy-MM-dd HH:mm:ss zzz",
            CultureInfo.InvariantCulture);

    public static string ToUnixSeconds(DateTimeOffset timestamp) =>
        timestamp.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);

    public static string ToUnixMilliseconds(DateTimeOffset timestamp) =>
        timestamp.ToUnixTimeMilliseconds().ToString(CultureInfo.InvariantCulture);

    public static string ToTicks(DateTimeOffset timestamp) =>
        timestamp.UtcDateTime.Ticks.ToString(CultureInfo.InvariantCulture);
}
