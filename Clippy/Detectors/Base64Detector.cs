using System.Text;
using Clippy.Models;

namespace Clippy.Detectors;

public sealed class Base64Detector : IClipboardDetector
{
    private static readonly UTF8Encoding StrictUtf8 = new(
        encoderShouldEmitUTF8Identifier: false,
        throwOnInvalidBytes: true);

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
            "Base64",
            content.Text.Trim(),
            canDecodeBase64: true);
    }

    public static bool TryDecode(string value, out string decodedText)
    {
        var compactValue = string.Concat(value.Where(character => !char.IsWhiteSpace(character)));
        if (compactValue.Length < 4 || compactValue.Length % 4 != 0)
        {
            decodedText = string.Empty;
            return false;
        }

        var bytes = new byte[compactValue.Length / 4 * 3];
        if (!Convert.TryFromBase64String(compactValue, bytes, out var bytesWritten))
        {
            decodedText = string.Empty;
            return false;
        }

        try
        {
            decodedText = StrictUtf8.GetString(bytes, 0, bytesWritten);
            if (decodedText.Length == 0 ||
                decodedText.Any(character =>
                    char.IsControl(character) &&
                    character is not ('\r' or '\n' or '\t')))
            {
                decodedText = string.Empty;
                return false;
            }

            return true;
        }
        catch (DecoderFallbackException)
        {
            decodedText = string.Empty;
            return false;
        }
    }
}
