using System.Globalization;
using Clippy.Models;

namespace Clippy.Detectors;

public sealed class TimestampDetector : IClipboardDetector
{
    public ClipboardItem? Detect(ClipboardContent content)
    {
        if (content.Kind != ClipboardContentKind.Text ||
            content.Text is null ||
            !TryParse(content.Text, out _))
        {
            return null;
        }

        return new ClipboardItem(
            content,
            "Timestamp",
            content.Text.Trim(),
            canTransformTimestamp: true);
    }

    public static bool TryParse(string value, out DateTimeOffset timestamp)
    {
        var candidate = value.Trim();
        if (TryParseUnixTimestamp(candidate, out timestamp))
        {
            return true;
        }

        var looksLikeDateTime =
            candidate.Contains('-') &&
            candidate.Contains(':') &&
            (candidate.Contains('T') || candidate.Contains(' '));

        return looksLikeDateTime &&
               DateTimeOffset.TryParse(
                   candidate,
                   CultureInfo.InvariantCulture,
                   DateTimeStyles.AllowWhiteSpaces | DateTimeStyles.RoundtripKind,
                   out timestamp);
    }

    private static bool TryParseUnixTimestamp(
        string value,
        out DateTimeOffset timestamp)
    {
        if (value.Length == 0)
        {
            timestamp = default;
            return false;
        }

        var digitCount = value[0] == '-' ? value.Length - 1 : value.Length;
        if (digitCount is not (10 or 13 or 18 or 19) ||
            !long.TryParse(
                value,
                NumberStyles.AllowLeadingSign,
                CultureInfo.InvariantCulture,
                out var numericTimestamp))
        {
            timestamp = default;
            return false;
        }

        try
        {
            timestamp = digitCount switch
            {
                10 => DateTimeOffset.FromUnixTimeSeconds(numericTimestamp),
                13 => DateTimeOffset.FromUnixTimeMilliseconds(numericTimestamp),
                _ => new DateTimeOffset(numericTimestamp, TimeSpan.Zero)
            };
            return true;
        }
        catch (ArgumentOutOfRangeException)
        {
            timestamp = default;
            return false;
        }
    }
}
