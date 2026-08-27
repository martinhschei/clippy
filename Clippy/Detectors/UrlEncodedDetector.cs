using Clippy.Models;

namespace Clippy.Detectors;

public sealed class UrlEncodedDetector : IClipboardDetector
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
            "URL Encoded",
            content.Text,
            canDecodeUrl: true);
    }

    public static bool TryDecode(string value, out string decodedText)
    {
        if (!ContainsPercentEscape(value))
        {
            decodedText = string.Empty;
            return false;
        }

        try
        {
            decodedText = Uri.UnescapeDataString(value);
            return decodedText != value;
        }
        catch (UriFormatException)
        {
            decodedText = string.Empty;
            return false;
        }
    }

    private static bool ContainsPercentEscape(string value)
    {
        for (var index = 0; index <= value.Length - 3; index++)
        {
            if (value[index] == '%' &&
                Uri.IsHexDigit(value[index + 1]) &&
                Uri.IsHexDigit(value[index + 2]))
            {
                return true;
            }
        }

        return false;
    }
}
