using System.Net;
using Clippy.Models;

namespace Clippy.Detectors;

public sealed class HtmlEncodedDetector : IClipboardDetector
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
            "HTML Encoded",
            content.Text,
            canDecodeHtml: true);
    }

    public static bool TryDecode(string value, out string decodedText)
    {
        decodedText = WebUtility.HtmlDecode(value);
        if (decodedText != value)
        {
            return true;
        }

        decodedText = string.Empty;
        return false;
    }
}
