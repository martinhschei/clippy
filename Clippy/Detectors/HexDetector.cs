using System.Text;
using Clippy.Models;

namespace Clippy.Detectors;

public sealed class HexDetector : IClipboardDetector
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
            "Hex",
            content.Text.Trim(),
            canDecodeHex: true);
    }

    public static bool TryDecode(string value, out string decodedText)
    {
        var candidate = string.Concat(
            value.Where(character => !char.IsWhiteSpace(character)));
        if (candidate.Length < 2 ||
            candidate.Length % 2 != 0 ||
            candidate.Any(character => !Uri.IsHexDigit(character)))
        {
            decodedText = string.Empty;
            return false;
        }

        try
        {
            var bytes = Convert.FromHexString(candidate);
            decodedText = StrictUtf8.GetString(bytes);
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
        catch (FormatException)
        {
            decodedText = string.Empty;
            return false;
        }
        catch (DecoderFallbackException)
        {
            decodedText = string.Empty;
            return false;
        }
    }
}
