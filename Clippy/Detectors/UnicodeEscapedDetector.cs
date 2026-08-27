using System.Globalization;
using System.Text.RegularExpressions;
using Clippy.Models;

namespace Clippy.Detectors;

public sealed partial class UnicodeEscapedDetector : IClipboardDetector
{
    public ClipboardItem? Detect(ClipboardContent content)
    {
        if (content.Kind != ClipboardContentKind.Text ||
            content.Text is null ||
            !TryDecode(content.Text, out _))
        {
            return null;
        }

        return new ClipboardItem(
            content,
            "Unicode Escaped",
            content.Text,
            canDecodeUnicode: true);
    }

    public static bool TryDecode(string value, out string decodedText)
    {
        if (!UnicodeEscapePattern().IsMatch(value))
        {
            decodedText = string.Empty;
            return false;
        }

        decodedText = UnicodeEscapePattern().Replace(
            value,
            match => ((char)int.Parse(
                match.Groups[1].Value,
                NumberStyles.HexNumber,
                CultureInfo.InvariantCulture)).ToString());
        if (HasUnpairedSurrogate(decodedText))
        {
            decodedText = string.Empty;
            return false;
        }

        return true;
    }

    private static bool HasUnpairedSurrogate(string value)
    {
        for (var index = 0; index < value.Length; index++)
        {
            if (char.IsHighSurrogate(value[index]))
            {
                if (index + 1 >= value.Length ||
                    !char.IsLowSurrogate(value[index + 1]))
                {
                    return true;
                }

                index++;
            }
            else if (char.IsLowSurrogate(value[index]))
            {
                return true;
            }
        }

        return false;
    }

    [GeneratedRegex(@"\\u([0-9A-Fa-f]{4})")]
    private static partial Regex UnicodeEscapePattern();
}
